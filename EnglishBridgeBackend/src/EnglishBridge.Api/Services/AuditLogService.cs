using System.Text.Json;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class AuditLogService(EnglishBridgeDataContext db) : IAuditLogService
{
    public const int MaxPageSize = 100;

    public async Task<ApiResponse<PaginatedResponse<AuditLogEntryDto>>> ListAsync(AuditLogQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        var entries = db.AuditLog.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.EntityType))
        {
            entries = entries.Where(e => e.EntityType == query.EntityType);
        }

        if (query.EntityId is { } entityId)
        {
            entries = entries.Where(e => e.EntityId == entityId);
        }

        if (query.ActorType is { } actorType)
        {
            entries = entries.Where(e => e.ActorType == actorType);
        }

        var offset = Math.Max(0, query.Offset);
        var limit = Math.Clamp(query.Limit, 1, MaxPageSize);
        var total = await entries.CountAsync(ct);
        var page = await entries
            .OrderByDescending(e => e.OccurredAt)
            .ThenByDescending(e => e.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(ct);

        var entityIds = page.Select(e => e.EntityId).Distinct().ToList();
        var latest = (await db.AuditLog
                .Where(e => entityIds.Contains(e.EntityId))
                .GroupBy(e => e.EntityId)
                .Select(g => g.OrderByDescending(e => e.OccurredAt).ThenByDescending(e => e.Id).Select(e => e.Id).First())
                .ToListAsync(ct))
            .ToHashSet();

        var data = page
            .Select(e => new AuditLogEntryDto(
                e.Id,
                e.OccurredAt,
                e.ActorType,
                e.ActorId,
                e.EntityType,
                e.EntityId,
                e.Action,
                ToElement(e.Before),
                ToElement(e.After),
                latest.Contains(e.Id)))
            .ToList();

        return ApiResponse<PaginatedResponse<AuditLogEntryDto>>.Ok(new PaginatedResponse<AuditLogEntryDto>(new PageMeta(offset, limit, total), data));
    }

    public async Task<ApiResponse> UndoAsync(Guid entryId, CancellationToken ct)
    {
        var entry = await db.AuditLog.AsNoTracking().FirstOrDefaultAsync(e => e.Id == entryId, ct);
        if (entry is null)
        {
            return ApiResponse.Fail(ContentErrorCodes.NotFound);
        }

        var isLatest = !await db.AuditLog.AnyAsync(
            e => e.EntityId == entry.EntityId && e.Id != entry.Id
                 && (e.OccurredAt > entry.OccurredAt || (e.OccurredAt == entry.OccurredAt && e.Id.CompareTo(entry.Id) > 0)),
            ct);
        if (!isLatest)
        {
            return ApiResponse.Fail(ContentErrorCodes.NotLatest);
        }

        var entity = await LoadAsync(entry.EntityType, entry.EntityId, ct);
        if (entity is null)
        {
            return ApiResponse.Fail(ContentErrorCodes.NotFound);
        }

        switch (entry.Action)
        {
            case AuditAction.Created or AuditAction.Restored:
                if (entity.DeletedAt is not null)
                {
                    return ApiResponse.Fail(ContentErrorCodes.InvalidStatus);
                }

                if (await HasChildrenAsync(entity, ct))
                {
                    return ApiResponse.Fail(ContentErrorCodes.NotEmpty);
                }

                db.Remove(entity);
                break;

            case AuditAction.Deleted:
                if (entity.DeletedAt is null)
                {
                    return ApiResponse.Fail(ContentErrorCodes.InvalidStatus);
                }

                if (!await ParentExistsAsync(entity, ct))
                {
                    return ApiResponse.Fail(ContentErrorCodes.ParentNotFound);
                }

                entity.DeletedAt = null;
                break;

            default:
                if (entity.DeletedAt is not null || entry.Before is null)
                {
                    return ApiResponse.Fail(ContentErrorCodes.InvalidStatus);
                }

                db.RestoreSnapshot(entity, entry.Before);
                break;
        }

        return await db.TrySaveAsync(ct) switch
        {
            ContentWrites.Outcome.Saved => ApiResponse.Ok(),
            ContentWrites.Outcome.UniqueViolation => ApiResponse.Fail(ContentErrorCodes.Duplicate),
            _ => ApiResponse.Fail(ContentErrorCodes.ConcurrentUpdate),
        };
    }

    private async Task<ContentEntity?> LoadAsync(string entityType, Guid id, CancellationToken ct) => entityType switch
    {
        nameof(Domain) => await db.Domains.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct),
        nameof(Theme) => await db.Themes.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct),
        nameof(Item) => await db.Items.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct),
        nameof(Lesson) => await db.Lessons.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct),
        nameof(Exercise) => await db.Exercises.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct),
        nameof(ImmersionResource) => await db.ImmersionResources.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct),
        _ => null,
    };

    private async Task<bool> HasChildrenAsync(ContentEntity entity, CancellationToken ct) => entity switch
    {
        Domain domain => await db.Themes.AnyAsync(t => t.DomainId == domain.Id, ct),
        Theme theme => await db.Items.AnyAsync(i => i.ThemeId == theme.Id, ct)
                       || await db.Lessons.AnyAsync(l => l.ThemeId == theme.Id, ct)
                       || await db.Exercises.AnyAsync(x => x.ThemeId == theme.Id, ct)
                       || await db.ImmersionResources.AnyAsync(r => r.ThemeId == theme.Id, ct),
        _ => false,
    };

    private async Task<bool> ParentExistsAsync(ContentEntity entity, CancellationToken ct) => entity switch
    {
        Theme theme => await db.Domains.AnyAsync(d => d.Id == theme.DomainId, ct),
        Item item => await db.Themes.AnyAsync(t => t.Id == item.ThemeId, ct),
        Lesson lesson => await db.Themes.AnyAsync(t => t.Id == lesson.ThemeId, ct),
        Exercise exercise => await db.Themes.AnyAsync(t => t.Id == exercise.ThemeId, ct),
        ImmersionResource resource => await db.Themes.AnyAsync(t => t.Id == resource.ThemeId, ct),
        _ => true,
    };

    private static JsonElement? ToElement(string? json)
    {
        if (json is null)
        {
            return null;
        }

        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
