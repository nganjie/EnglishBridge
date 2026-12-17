using System.Text.Json;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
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
                ToElement(e.After)))
            .ToList();

        return ApiResponse<PaginatedResponse<AuditLogEntryDto>>.Ok(new PaginatedResponse<AuditLogEntryDto>(new PageMeta(offset, limit, total), data));
    }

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
