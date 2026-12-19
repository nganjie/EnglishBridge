using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class ReviewService(EnglishBridgeDataContext db) : IReviewService
{
    public const int MaxPageSize = 100;

    public async Task<ApiResponse<PaginatedResponse<ReviewEntryDto>>> ListAsync(ReviewQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        var status = query.Status ?? ContentStatus.PendingReview;

        var items = db.Items.AsNoTracking().Where(i => i.Status == status);
        var lessons = db.Lessons.AsNoTracking().Where(l => l.Status == status);
        var exercises = db.Exercises.AsNoTracking().Where(e => e.Status == status);
        var resources = db.ImmersionResources.AsNoTracking().Where(r => r.Status == status);
        if (query.ThemeId is { } themeId)
        {
            items = items.Where(i => i.ThemeId == themeId);
            lessons = lessons.Where(l => l.ThemeId == themeId);
            exercises = exercises.Where(e => e.ThemeId == themeId);
            resources = resources.Where(r => r.ThemeId == themeId);
        }

        if (query.Level is { } level)
        {
            items = items.Where(i => i.Level == level);
            lessons = lessons.Where(l => l.Level == level);
            exercises = exercises.Where(e => e.Level == level);
            resources = resources.Where(r => r.Level == level);
        }

        if (query.Type is { } type)
        {
            items = items.Where(i => i.Type == type);
        }

        // Projection anonyme de même forme des deux côtés : EF Core ne traduit l'union qu'ainsi.
        var itemEntries = items.Select(i => new
        {
            Kind = ReviewKind.Item, i.Id, i.ThemeId, ThemeName = i.Theme!.Name, i.Level, Type = (ItemType?)i.Type,
            Text = i.English, Translation = (string?)i.French, i.Status, i.Source, i.Version, i.CreatedAt, i.UpdatedAt,
            i.HumanAudioUrl, i.PronunciationCheckNeeded, i.ImageUrl, Link = (string?)null,
        });
        var lessonEntries = lessons.Select(l => new
        {
            Kind = ReviewKind.Lesson, l.Id, l.ThemeId, ThemeName = l.Theme!.Name, l.Level, Type = (ItemType?)null,
            Text = l.Title, Translation = (string?)null, l.Status, l.Source, l.Version, l.CreatedAt, l.UpdatedAt,
            HumanAudioUrl = (string?)null, PronunciationCheckNeeded = false, ImageUrl = (string?)null, Link = (string?)null,
        });

        var exerciseEntries = exercises.Select(e => new
        {
            Kind = ReviewKind.Exercise, e.Id, e.ThemeId, ThemeName = e.Theme!.Name, e.Level, Type = (ItemType?)null,
            Text = e.Prompt, Translation = e.PromptTranslation, e.Status, e.Source, e.Version, e.CreatedAt, e.UpdatedAt,
            HumanAudioUrl = (string?)null, PronunciationCheckNeeded = false, ImageUrl = (string?)null, Link = (string?)null,
        });

        var resourceEntries = resources.Select(r => new
        {
            Kind = ReviewKind.Resource, r.Id, r.ThemeId, ThemeName = r.Theme!.Name, r.Level, Type = (ItemType?)null,
            Text = r.Title, Translation = (string?)r.Summary, r.Status, r.Source, r.Version, r.CreatedAt, r.UpdatedAt,
            HumanAudioUrl = (string?)null, PronunciationCheckNeeded = false, ImageUrl = (string?)null, Link = r.Url,
        });

        // Un filtre de type d'élément exclut les mini-cours et les exercices, qui n'en ont pas.
        var entries = query.Kind switch
        {
            ReviewKind.Item => itemEntries,
            _ when query.Type is not null => query.Kind is null ? itemEntries : itemEntries.Where(_ => false),
            ReviewKind.Lesson => lessonEntries,
            ReviewKind.Exercise => exerciseEntries,
            ReviewKind.Resource => resourceEntries,
            _ => itemEntries.Concat(lessonEntries).Concat(exerciseEntries).Concat(resourceEntries),
        };

        var offset = Math.Max(0, query.Offset);
        var limit = Math.Clamp(query.Limit, 1, MaxPageSize);
        var total = await entries.CountAsync(ct);
        var rows = await entries
            .OrderByDescending(e => e.CreatedAt)
            .ThenBy(e => e.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(ct);
        var page = rows
            .Select(e => new ReviewEntryDto(
                e.Kind, e.Id, e.ThemeId, e.ThemeName, e.Level, e.Type, e.Text, e.Translation,
                e.Status, e.Source, e.Version, e.CreatedAt, e.UpdatedAt, e.HumanAudioUrl, e.PronunciationCheckNeeded, e.ImageUrl, e.Link))
            .ToList();

        return ApiResponse<PaginatedResponse<ReviewEntryDto>>.Ok(new PaginatedResponse<ReviewEntryDto>(new PageMeta(offset, limit, total), page));
    }

    public async Task<ApiResponse<ReviewCountDto>> CountAsync(CancellationToken ct)
        => ApiResponse<ReviewCountDto>.Ok(new ReviewCountDto(
            await db.Items.CountAsync(i => i.Status == ContentStatus.PendingReview, ct),
            await db.Lessons.CountAsync(l => l.Status == ContentStatus.PendingReview, ct),
            await db.Exercises.CountAsync(e => e.Status == ContentStatus.PendingReview, ct),
            await db.ImmersionResources.CountAsync(r => r.Status == ContentStatus.PendingReview, ct)));

    public Task<ApiResponse<ReviewReport>> ValidateAsync(ReviewSelection selection, CancellationToken ct)
        => ApplyAsync(selection, ContentStatus.Validated, ct);

    public async Task<ApiResponse<ValidateAllReport>> ValidateAllAsync(ReviewQuery filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);

        // Même règle que la liste : un filtre de type d'élément ne garde que les éléments.
        bool Includes(ReviewKind kind) => filter.Kind == kind || (filter.Kind is null && (filter.Type is null || kind == ReviewKind.Item));

        var items = Includes(ReviewKind.Item)
            ? await db.Items.Where(e => e.Status == ContentStatus.PendingReview
                && (filter.ThemeId == null || e.ThemeId == filter.ThemeId)
                && (filter.Level == null || e.Level == filter.Level)
                && (filter.Type == null || e.Type == filter.Type)).ToListAsync(ct)
            : [];
        var lessons = Includes(ReviewKind.Lesson)
            ? await db.Lessons.Where(e => e.Status == ContentStatus.PendingReview
                && (filter.ThemeId == null || e.ThemeId == filter.ThemeId)
                && (filter.Level == null || e.Level == filter.Level)).ToListAsync(ct)
            : [];
        var exercises = Includes(ReviewKind.Exercise)
            ? await db.Exercises.Where(e => e.Status == ContentStatus.PendingReview
                && (filter.ThemeId == null || e.ThemeId == filter.ThemeId)
                && (filter.Level == null || e.Level == filter.Level)).ToListAsync(ct)
            : [];
        var resources = Includes(ReviewKind.Resource)
            ? await db.ImmersionResources.Where(e => e.Status == ContentStatus.PendingReview
                && (filter.ThemeId == null || e.ThemeId == filter.ThemeId)
                && (filter.Level == null || e.Level == filter.Level)).ToListAsync(ct)
            : [];

        foreach (var entity in items.Cast<ContentEntity>().Concat(lessons).Concat(exercises).Concat(resources))
        {
            entity.RejectionReason = null;
        }

        items.ForEach(i => i.Status = ContentStatus.Validated);
        lessons.ForEach(l => l.Status = ContentStatus.Validated);
        exercises.ForEach(e => e.Status = ContentStatus.Validated);
        resources.ForEach(r => r.Status = ContentStatus.Validated);

        return await db.TrySaveAsync(ct) == ContentWrites.Outcome.Saved
            ? ApiResponse<ValidateAllReport>.Ok(new ValidateAllReport(items.Count, lessons.Count, exercises.Count, resources.Count))
            : ApiResponse<ValidateAllReport>.Fail(ContentErrorCodes.ConcurrentUpdate);

    }

    public Task<ApiResponse<ReviewReport>> RejectAsync(ReviewSelection selection, CancellationToken ct)
        => ApplyAsync(selection, ContentStatus.Rejected, ct);

    private async Task<ApiResponse<ReviewReport>> ApplyAsync(ReviewSelection selection, ContentStatus target, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(selection);
        var items = selection.Items ?? [];
        var lessons = selection.Lessons ?? [];
        var exercises = selection.Exercises ?? [];
        var resources = selection.Resources ?? [];
        if (items.Count + lessons.Count + exercises.Count + resources.Count == 0)
        {
            return new RequestValidation().Add("items", FieldErrorCodes.Required).ToFailure<ReviewReport>();
        }

        var reasonCheck = new RequestValidation().Optional("reason", selection.Reason, RequestValidation.TextMaxLength);
        if (!reasonCheck.IsValid)
        {
            return reasonCheck.ToFailure<ReviewReport>();
        }

        var reason = target == ContentStatus.Rejected ? RequestValidation.CleanOptional(selection.Reason) : null;

        var results = new List<ReviewLineResult>(items.Count + lessons.Count + exercises.Count + resources.Count);
        foreach (var line in items)
        {
            var item = await db.Items.FirstOrDefaultAsync(i => i.Id == line.Id, ct);
            results.Add(await ChangeStatusAsync(ReviewKind.Item, line, item, item is null ? null : () => item.Status, s => item!.Status = s, target, reason, ct));
        }

        foreach (var line in lessons)
        {
            var lesson = await db.Lessons.FirstOrDefaultAsync(l => l.Id == line.Id, ct);
            results.Add(await ChangeStatusAsync(ReviewKind.Lesson, line, lesson, lesson is null ? null : () => lesson.Status, s => lesson!.Status = s, target, reason, ct));
        }

        foreach (var line in exercises)
        {
            var exercise = await db.Exercises.FirstOrDefaultAsync(e => e.Id == line.Id, ct);
            results.Add(await ChangeStatusAsync(ReviewKind.Exercise, line, exercise, exercise is null ? null : () => exercise.Status, s => exercise!.Status = s, target, reason, ct));
        }

        foreach (var line in resources)
        {
            var resource = await db.ImmersionResources.FirstOrDefaultAsync(r => r.Id == line.Id, ct);
            results.Add(await ChangeStatusAsync(ReviewKind.Resource, line, resource, resource is null ? null : () => resource.Status, s => resource!.Status = s, target, reason, ct));
        }

        var succeeded = results.Count(r => r.Success);
        return ApiResponse<ReviewReport>.Ok(new ReviewReport(succeeded, results.Count - succeeded, results));
    }

    /// <summary>Chaque ligne est enregistrée seule : un conflit de version ne touche que la sienne.</summary>
    private async Task<ReviewLineResult> ChangeStatusAsync(
        ReviewKind kind,
        ReviewTarget line,
        ContentEntity? entity,
        Func<ContentStatus>? current,
        Action<ContentStatus> set,
        ContentStatus target,
        string? reason,
        CancellationToken ct)
    {
        if (entity is null || current is null)
        {
            return new ReviewLineResult(kind, line.Id, false, ContentErrorCodes.NotFound);
        }

        if (current() == target)
        {
            db.Entry(entity).State = EntityState.Detached;
            return new ReviewLineResult(kind, line.Id, false, ContentErrorCodes.InvalidStatus);
        }

        db.ExpectVersion(entity, line.Version);
        set(target);
        entity.RejectionReason = reason;
        return await db.TrySaveAsync(ct) == ContentWrites.Outcome.Saved
            ? new ReviewLineResult(kind, line.Id, true, null)
            : new ReviewLineResult(kind, line.Id, false, ContentErrorCodes.ConcurrentUpdate);
    }
}
