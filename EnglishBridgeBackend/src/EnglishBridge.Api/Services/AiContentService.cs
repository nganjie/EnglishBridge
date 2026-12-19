using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Models;
using EnglishBridge.Models.Ai;
using EnglishBridge.Models.Content;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class AiContentService(EnglishBridgeDataContext db, IDomainService domainService, IItemService itemService) : IAiContentService
{
    public const int MaxBatchSize = 50;

    public const int MaxRejections = 100;

    public async Task<ApiResponse<IReadOnlyList<CoverageThemeDto>>> GetCoverageAsync(CefrLevel level, CancellationToken ct)
    {
        var tree = (await domainService.GetTreeAsync(ct)).Data ?? [];

        static Dictionary<Guid, (int Live, int Pending)> Tally(IEnumerable<(Guid ThemeId, ContentStatus Status, int Count)> rows)
            => rows.GroupBy(r => r.ThemeId).ToDictionary(
                g => g.Key,
                g => (g.Where(r => r.Status != ContentStatus.Rejected).Sum(r => r.Count), g.Where(r => r.Status == ContentStatus.PendingReview).Sum(r => r.Count)));

        var items = Tally((await db.Items.AsNoTracking().Where(i => i.Level == level)
            .GroupBy(i => new { i.ThemeId, i.Status }).Select(g => new { g.Key.ThemeId, g.Key.Status, Count = g.Count() }).ToListAsync(ct))
            .Select(r => (r.ThemeId, r.Status, r.Count)));
        var lessons = Tally((await db.Lessons.AsNoTracking().Where(l => l.Level == level)
            .GroupBy(l => new { l.ThemeId, l.Status }).Select(g => new { g.Key.ThemeId, g.Key.Status, Count = g.Count() }).ToListAsync(ct))
            .Select(r => (r.ThemeId, r.Status, r.Count)));
        var exercises = Tally((await db.Exercises.AsNoTracking().Where(e => e.Level == level)
            .GroupBy(e => new { e.ThemeId, e.Status }).Select(g => new { g.Key.ThemeId, g.Key.Status, Count = g.Count() }).ToListAsync(ct))
            .Select(r => (r.ThemeId, r.Status, r.Count)));
        var resources = Tally((await db.ImmersionResources.AsNoTracking().Where(r => r.Level == level)
            .GroupBy(r => new { r.ThemeId, r.Status }).Select(g => new { g.Key.ThemeId, g.Key.Status, Count = g.Count() }).ToListAsync(ct))
            .Select(r => (r.ThemeId, r.Status, r.Count)));

        IReadOnlyList<CoverageThemeDto> coverage = tree
            .SelectMany(d => d.Themes.Select(t =>
            {
                var i = items.GetValueOrDefault(t.Id);
                var l = lessons.GetValueOrDefault(t.Id);
                var e = exercises.GetValueOrDefault(t.Id);
                var r = resources.GetValueOrDefault(t.Id);
                var missing = new List<string>();
                Missing(missing, "items", i.Live, CoverageTargets.Items);
                Missing(missing, "lessons", l.Live, CoverageTargets.Lessons);
                Missing(missing, "exercises", e.Live, CoverageTargets.Exercises);
                Missing(missing, "resources", r.Live, CoverageTargets.Resources);
                return new CoverageThemeDto(
                    d.Id, d.Name, t.Id, t.Name, d.IsActive && t.IsActive, level,
                    i.Live, l.Live, e.Live, r.Live, i.Pending + l.Pending + e.Pending + r.Pending, missing);
            }))
            .ToList();
        return ApiResponse<IReadOnlyList<CoverageThemeDto>>.Ok(coverage);
    }

    public async Task<ApiResponse<IReadOnlyList<RejectionDto>>> ListRejectionsAsync(int? limit, CancellationToken ct)
    {
        var take = Math.Clamp(limit ?? 50, 1, MaxRejections);
        var items = await db.Items.AsNoTracking().Where(x => x.Status == ContentStatus.Rejected).OrderByDescending(x => x.UpdatedAt).Take(take)
            .Select(x => new RejectionDto(ReviewKind.Item, x.Id, x.ThemeId, x.Theme!.Name, x.Level, x.English + " — " + x.French, x.RejectionReason, x.UpdatedAt))
            .ToListAsync(ct);
        var lessons = await db.Lessons.AsNoTracking().Where(x => x.Status == ContentStatus.Rejected).OrderByDescending(x => x.UpdatedAt).Take(take)
            .Select(x => new RejectionDto(ReviewKind.Lesson, x.Id, x.ThemeId, x.Theme!.Name, x.Level, x.Title, x.RejectionReason, x.UpdatedAt))
            .ToListAsync(ct);
        var exercises = await db.Exercises.AsNoTracking().Where(x => x.Status == ContentStatus.Rejected).OrderByDescending(x => x.UpdatedAt).Take(take)
            .Select(x => new RejectionDto(ReviewKind.Exercise, x.Id, x.ThemeId, x.Theme!.Name, x.Level, x.Prompt, x.RejectionReason, x.UpdatedAt))
            .ToListAsync(ct);
        var resources = await db.ImmersionResources.AsNoTracking().Where(x => x.Status == ContentStatus.Rejected).OrderByDescending(x => x.UpdatedAt).Take(take)
            .Select(x => new RejectionDto(ReviewKind.Resource, x.Id, x.ThemeId, x.Theme!.Name, x.Level, x.Title, x.RejectionReason, x.UpdatedAt))
            .ToListAsync(ct);

        IReadOnlyList<RejectionDto> all = items.Concat(lessons).Concat(exercises).Concat(resources)
            .OrderByDescending(x => x.RejectedAt)
            .Take(take)
            .ToList();
        return ApiResponse<IReadOnlyList<RejectionDto>>.Ok(all);
    }

    private static void Missing(List<string> missing, string kind, int count, int target)
    {
        if (count < target)
        {
            missing.Add($"{kind}: {count}/{target}");
        }
    }

    public async Task<ApiResponse<IReadOnlyList<AiCatalogDomainDto>>> GetCatalogAsync(CancellationToken ct)
    {
        var tree = (await domainService.GetTreeAsync(ct)).Data ?? [];

        var itemCounts = await db.Items.AsNoTracking()
            .GroupBy(i => new { i.ThemeId, i.Level, i.Status })
            .Select(g => new { g.Key.ThemeId, g.Key.Level, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);
        var lessonCounts = await db.Lessons.AsNoTracking()
            .GroupBy(l => new { l.ThemeId, l.Level, l.Status })
            .Select(g => new { g.Key.ThemeId, g.Key.Level, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);
        var exerciseCounts = await db.Exercises.AsNoTracking()
            .GroupBy(e => new { e.ThemeId, e.Level, e.Status })
            .Select(g => new { g.Key.ThemeId, g.Key.Level, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);

        var counts = itemCounts.Select(c => (c.ThemeId, c.Level, c.Status))
            .Union(lessonCounts.Select(c => (c.ThemeId, c.Level, c.Status)))
            .Union(exerciseCounts.Select(c => (c.ThemeId, c.Level, c.Status)))
            .Select(key => (key.ThemeId, Count: new ContentCountDto(
                key.Level,
                key.Status,
                itemCounts.Where(c => (c.ThemeId, c.Level, c.Status) == key).Sum(c => c.Count),
                lessonCounts.Where(c => (c.ThemeId, c.Level, c.Status) == key).Sum(c => c.Count),
                exerciseCounts.Where(c => (c.ThemeId, c.Level, c.Status) == key).Sum(c => c.Count))))
            .ToLookup(x => x.ThemeId, x => x.Count);

        IReadOnlyList<AiCatalogDomainDto> catalog = tree
            .Select(d => new AiCatalogDomainDto(
                d.Id,
                d.Name,
                d.Position,
                d.IsActive,
                d.Version,
                d.Themes.Select(t => new AiCatalogThemeDto(
                    t.Id,
                    t.Name,
                    t.Description,
                    t.Position,
                    t.IsActive,
                    t.Version,
                    counts[t.Id].OrderBy(c => c.Level).ThenBy(c => c.Status).ToList())).ToList()))
            .ToList();

        return ApiResponse<IReadOnlyList<AiCatalogDomainDto>>.Ok(catalog);
    }

    public async Task<ApiResponse<AiThemeContentDto>> GetThemeContentAsync(Guid themeId, CefrLevel? level, CancellationToken ct)
    {
        var theme = await db.Themes.AsNoTracking().Where(t => t.Id == themeId).Select(t => new { t.Id, t.Name }).FirstOrDefaultAsync(ct);
        if (theme is null)
        {
            return ApiResponse<AiThemeContentDto>.Fail(ContentErrorCodes.NotFound);
        }

        var items = db.Items.AsNoTracking().Where(i => i.ThemeId == themeId);
        var lessons = db.Lessons.AsNoTracking().Where(l => l.ThemeId == themeId);
        var exercises = db.Exercises.AsNoTracking().Where(e => e.ThemeId == themeId);
        if (level is { } only)
        {
            items = items.Where(i => i.Level == only);
            lessons = lessons.Where(l => l.Level == only);
            exercises = exercises.Where(e => e.Level == only);
        }

        var content = new AiThemeContentDto(
            theme.Id,
            theme.Name,
            await items.OrderBy(i => i.Level).ThenBy(i => i.English).Select(ItemService.ToDto).ToListAsync(ct),
            await lessons.OrderBy(l => l.Level).ThenBy(l => l.Title).Select(LessonService.ToDto).ToListAsync(ct),
            await exercises.OrderBy(e => e.Level).ThenBy(e => e.Type).ThenBy(e => e.Prompt).Select(ExerciseService.ToDto).ToListAsync(ct));

        return ApiResponse<AiThemeContentDto>.Ok(content);
    }

    public async Task<ApiResponse<AddItemsReport>> AddItemsAsync(Guid themeId, AddItemsRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validation = new RequestValidation().Defined("level", request.Level);
        if (request.Items is null || request.Items.Count == 0)
        {
            validation.Add("items", FieldErrorCodes.Required);
        }
        else if (request.Items.Count > MaxBatchSize)
        {
            validation.Add("items", FieldErrorCodes.TooLong);
        }

        if (!validation.IsValid)
        {
            return validation.ToFailure<AddItemsReport>();
        }

        if (!await db.Themes.AnyAsync(t => t.Id == themeId, ct))
        {
            return ApiResponse<AddItemsReport>.Fail(ContentErrorCodes.NotFound);
        }

        var results = new List<AddItemResult>(request.Items!.Count);
        for (var index = 0; index < request.Items.Count; index++)
        {
            var item = request.Items[index];
            var created = await itemService.CreateAsync(
                new SaveItemRequest(
                    themeId,
                    request.Level,
                    item?.Type,
                    item?.English,
                    item?.French,
                    item?.Phonetic,
                    item?.Notes,
                    item?.Examples,
                    HumanAudioUrl: item?.HumanAudioUrl,
                    PronunciationCheckNeeded: item?.PronunciationCheckNeeded ?? false,
                    ImageUrl: item?.ImageUrl,
                    ImageCredit: item?.ImageCredit),
                ct);

            var outcome = created.Success ? AddItemOutcome.Created
                : created.ErrorCode == ContentErrorCodes.Duplicate ? AddItemOutcome.Duplicate
                : AddItemOutcome.Invalid;
            results.Add(new AddItemResult(index, item?.English?.Trim(), outcome, created.ErrorCode, created.Data, created.Details));
        }

        return ApiResponse<AddItemsReport>.Ok(new AddItemsReport(
            results.Count(r => r.Outcome == AddItemOutcome.Created),
            results.Count(r => r.Outcome == AddItemOutcome.Duplicate),
            results.Count(r => r.Outcome == AddItemOutcome.Invalid),
            results));
    }
}
