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
