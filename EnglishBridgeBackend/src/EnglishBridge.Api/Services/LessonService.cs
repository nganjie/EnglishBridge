using System.Linq.Expressions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class LessonService(EnglishBridgeDataContext db, ICurrentUserService currentUser) : ILessonService
{
    internal static readonly Expression<Func<Lesson, LessonDto>> ToDto = l => new LessonDto(
        l.Id,
        l.ThemeId,
        l.Level,
        l.Title,
        l.SummaryEn,
        l.SummaryFr,
        l.ExplanationEn,
        l.ExplanationFr,
        l.Examples,
        l.Pitfalls,
        l.Status,
        l.Source,
        l.Version,
        l.UpdatedAt,
        l.ImageUrl,
        l.ImageCredit);

    public async Task<ApiResponse<IReadOnlyList<LessonDto>>> ListAsync(Guid? themeId, CefrLevel? level, CancellationToken ct)
    {
        var lessons = db.Lessons.AsNoTracking();
        if (themeId is { } t)
        {
            lessons = lessons.Where(l => l.ThemeId == t);
        }

        if (level is { } l)
        {
            lessons = lessons.Where(x => x.Level == l);
        }

        IReadOnlyList<LessonDto> result = await lessons.OrderBy(x => x.Level).ThenBy(x => x.Title).Select(ToDto).ToListAsync(ct);
        return ApiResponse<IReadOnlyList<LessonDto>>.Ok(result);
    }

    public async Task<ApiResponse<LessonDto>> GetAsync(Guid id, CancellationToken ct)
    {
        var lesson = await db.Lessons.AsNoTracking().Where(l => l.Id == id).Select(ToDto).FirstOrDefaultAsync(ct);
        return lesson is null ? ApiResponse<LessonDto>.Fail(ContentErrorCodes.NotFound) : ApiResponse<LessonDto>.Ok(lesson);
    }

    public async Task<ApiResponse<LessonDto>> CreateAsync(SaveLessonRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var refusal = await CheckAsync(request, null, ct);
        if (refusal is not null)
        {
            return refusal;
        }

        var (status, source) = ContentAuthorship.For(currentUser);
        var lesson = new Lesson
        {
            ThemeId = request.ThemeId,
            Title = string.Empty,
            SummaryEn = string.Empty,
            SummaryFr = string.Empty,
            ExplanationEn = string.Empty,
            ExplanationFr = string.Empty,
            Status = status,
            Source = source,
        };
        Apply(lesson, request);
        db.Lessons.Add(lesson);

        return await SaveAndReturnAsync(lesson.Id, ct);
    }

    public async Task<ApiResponse<LessonDto>> UpdateAsync(Guid id, SaveLessonRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var lesson = await db.Lessons.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (lesson is null)
        {
            return ApiResponse<LessonDto>.Fail(ContentErrorCodes.NotFound);
        }

        var refusal = await CheckAsync(request, id, ct);
        if (refusal is not null)
        {
            return refusal;
        }

        db.ExpectVersion(lesson, request.Version!.Value);
        lesson.ThemeId = request.ThemeId;
        Apply(lesson, request);
        lesson.Status = ContentAuthorship.AfterUpdate(currentUser, lesson.Status);

        return await SaveAndReturnAsync(id, ct);
    }

    public async Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct)
    {
        var lesson = await db.Lessons.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (lesson is null)
        {
            return ApiResponse.Fail(ContentErrorCodes.NotFound);
        }

        db.Lessons.Remove(lesson);
        return await db.TrySaveAsync(ct) == ContentWrites.Outcome.Saved
            ? ApiResponse.Ok()
            : ApiResponse.Fail(ContentErrorCodes.ConcurrentUpdate);
    }

    public async Task<ApiResponse<IReadOnlyList<LessonDto>>> GetValidatedForThemeAsync(Guid themeId, CefrLevel? level, CancellationToken ct)
    {
        if (!await db.Themes.AnyAsync(t => t.Id == themeId && t.IsActive && t.Domain!.IsActive, ct))
        {
            return ApiResponse<IReadOnlyList<LessonDto>>.Fail(ContentErrorCodes.NotFound);
        }

        var lessons = db.Lessons.AsNoTracking().Where(l => l.ThemeId == themeId && l.Status == ContentStatus.Validated);
        if (level is { } lv)
        {
            lessons = lessons.Where(l => l.Level == lv);
        }

        IReadOnlyList<LessonDto> result = await lessons.OrderBy(l => l.Level).ThenBy(l => l.Title).Select(ToDto).ToListAsync(ct);
        return ApiResponse<IReadOnlyList<LessonDto>>.Ok(result);
    }

    internal static RequestValidation Validate(SaveLessonRequest request, bool versionRequired)
    {
        var validation = new RequestValidation()
            .Defined("level", request.Level)
            .Required("title", request.Title, RequestValidation.NameMaxLength * 2)
            .Required("summary_en", request.SummaryEn, RequestValidation.LongTextMaxLength)
            .Required("summary_fr", request.SummaryFr, RequestValidation.LongTextMaxLength)
            .Required("explanation_en", request.ExplanationEn, RequestValidation.LongTextMaxLength)
            .Required("explanation_fr", request.ExplanationFr, RequestValidation.LongTextMaxLength)
            .BilingualList("examples", request.Examples, atLeastOne: true)
            .BilingualList("pitfalls", request.Pitfalls, atLeastOne: false)
            .Image("image_url", "image_credit", request.ImageUrl, request.ImageCredit);

        return versionRequired ? validation.Present("version", request.Version) : validation;
    }

    private async Task<ApiResponse<LessonDto>?> CheckAsync(SaveLessonRequest request, Guid? exceptId, CancellationToken ct)
    {
        var validation = Validate(request, exceptId is not null);
        if (!validation.IsValid)
        {
            return validation.ToFailure<LessonDto>();
        }

        if (!await db.Themes.AnyAsync(t => t.Id == request.ThemeId, ct))
        {
            return ApiResponse<LessonDto>.Fail(ContentErrorCodes.ParentNotFound);
        }

        var pattern = TextMatching.Literal(request.Title!.Trim());
        var taken = await db.Lessons.AnyAsync(
            l => l.ThemeId == request.ThemeId && l.Level == request.Level && l.Id != exceptId
                 && EF.Functions.ILike(l.Title, pattern, TextMatching.EscapeCharacter),
            ct);

        return taken ? ApiResponse<LessonDto>.Fail(ContentErrorCodes.NameTaken) : null;
    }

    private static void Apply(Lesson lesson, SaveLessonRequest request)
    {
        lesson.Level = request.Level!.Value;
        lesson.Title = RequestValidation.Clean(request.Title!);
        lesson.SummaryEn = RequestValidation.Clean(request.SummaryEn!);
        lesson.SummaryFr = RequestValidation.Clean(request.SummaryFr!);
        lesson.ExplanationEn = RequestValidation.Clean(request.ExplanationEn!);
        lesson.ExplanationFr = RequestValidation.Clean(request.ExplanationFr!);
        lesson.Examples = RequestValidation.Clean(request.Examples);
        lesson.Pitfalls = RequestValidation.Clean(request.Pitfalls);
        (lesson.ImageUrl, lesson.ImageCredit) = RequestValidation.CleanImage(request.ImageUrl, request.ImageCredit);
    }

    private async Task<ApiResponse<LessonDto>> SaveAndReturnAsync(Guid id, CancellationToken ct)
        => await db.TrySaveAsync(ct) switch
        {
            ContentWrites.Outcome.ConcurrentUpdate => ApiResponse<LessonDto>.Fail(ContentErrorCodes.ConcurrentUpdate),
            ContentWrites.Outcome.UniqueViolation => ApiResponse<LessonDto>.Fail(ContentErrorCodes.NameTaken),
            _ => await GetAsync(id, ct),
        };
}
