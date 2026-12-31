using System.Linq.Expressions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class ExerciseService(EnglishBridgeDataContext db, ICurrentUserService currentUser) : IExerciseService
{
    /// <summary>Marque du trou d'une phrase à compléter.</summary>
    public const string Blank = "___";

    public const int MinChoices = 3;

    public const int MaxChoices = 5;

    internal static readonly Expression<Func<Exercise, ExerciseDto>> ToDto = e => new ExerciseDto(
        e.Id,
        e.ThemeId,
        e.Level,
        e.Type,
        e.Direction,
        e.Prompt,
        e.PromptTranslation,
        e.Choices,
        e.Answers,
        e.Explanation,
        e.ItemIds,
        e.LessonId,
        e.Status,
        e.Source,
        e.Version,
        e.UpdatedAt,
        e.ImageUrl,
        e.ImageCredit);

    public async Task<ApiResponse<IReadOnlyList<ExerciseDto>>> ListAsync(ExerciseQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        var exercises = db.Exercises.AsNoTracking();
        if (query.ThemeId is { } themeId)
        {
            exercises = exercises.Where(e => e.ThemeId == themeId);
        }

        if (query.Level is { } level)
        {
            exercises = exercises.Where(e => e.Level == level);
        }

        if (query.Type is { } type)
        {
            exercises = exercises.Where(e => e.Type == type);
        }

        if (query.Status is { } status)
        {
            exercises = exercises.Where(e => e.Status == status);
        }

        IReadOnlyList<ExerciseDto> result = await exercises
            .OrderBy(e => e.Level).ThenBy(e => e.Type).ThenBy(e => e.Prompt)
            .Select(ToDto)
            .ToListAsync(ct);
        return ApiResponse<IReadOnlyList<ExerciseDto>>.Ok(result);
    }

    public async Task<ApiResponse<ExerciseDto>> GetAsync(Guid id, CancellationToken ct)
    {
        var exercise = await db.Exercises.AsNoTracking().Where(e => e.Id == id).Select(ToDto).FirstOrDefaultAsync(ct);
        return exercise is null ? ApiResponse<ExerciseDto>.Fail(ContentErrorCodes.NotFound) : ApiResponse<ExerciseDto>.Ok(exercise);
    }

    public async Task<ApiResponse<ExerciseDto>> CreateAsync(SaveExerciseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var refusal = await CheckAsync(request, null, ct);
        if (refusal is not null)
        {
            return refusal;
        }

        var (status, source) = ContentAuthorship.For(currentUser);
        var exercise = new Exercise { ThemeId = request.ThemeId, Prompt = string.Empty, Status = status, Source = source };
        Apply(exercise, request);
        db.Exercises.Add(exercise);

        return await SaveAndReturnAsync(exercise.Id, ct);
    }

    public async Task<ApiResponse<ExerciseDto>> UpdateAsync(Guid id, SaveExerciseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var exercise = await db.Exercises.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (exercise is null)
        {
            return ApiResponse<ExerciseDto>.Fail(ContentErrorCodes.NotFound);
        }

        var refusal = await CheckAsync(request, id, ct);
        if (refusal is not null)
        {
            return refusal;
        }

        db.ExpectVersion(exercise, request.Version!.Value);
        exercise.ThemeId = request.ThemeId;
        Apply(exercise, request);
        exercise.Status = ContentAuthorship.AfterUpdate(currentUser, exercise.Status);

        return await SaveAndReturnAsync(id, ct);
    }

    public async Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct)
    {
        var exercise = await db.Exercises.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (exercise is null)
        {
            return ApiResponse.Fail(ContentErrorCodes.NotFound);
        }

        db.Exercises.Remove(exercise);
        return await db.TrySaveAsync(ct) == ContentWrites.Outcome.Saved
            ? ApiResponse.Ok()
            : ApiResponse.Fail(ContentErrorCodes.ConcurrentUpdate);
    }

    /// <summary>Champs et forme propre à chaque type (spec quiz-tests, Q1) ; sans base, réutilisé par l'import.</summary>
    internal static RequestValidation Validate(SaveExerciseRequest request, bool versionRequired)
    {
        var validation = new RequestValidation()
            .Defined("level", request.Level)
            .Defined("type", request.Type)
            .Required("prompt", request.Prompt, RequestValidation.TextMaxLength)
            .Optional("prompt_translation", request.PromptTranslation, RequestValidation.TextMaxLength)
            .Optional("explanation", request.Explanation, RequestValidation.LongTextMaxLength)
            .Image("image_url", "image_credit", request.ImageUrl, request.ImageCredit);

        var answers = Clean(request.Answers);
        if (answers.Count == 0 || answers.Count != (request.Answers?.Count ?? 0))
        {
            validation.Add("answers", FieldErrorCodes.Required);
        }
        else if (answers.Any(a => a.Length > RequestValidation.TextMaxLength))
        {
            validation.Add("answers", FieldErrorCodes.TooLong);
        }

        var choices = Clean(request.Choices);
        var type = request.Type;
        if (type == ExerciseType.MultipleChoice)
        {
            var distinct = choices.Distinct(StringComparer.OrdinalIgnoreCase).Count();
            if (choices.Count is < MinChoices or > MaxChoices || distinct != choices.Count || choices.Count != (request.Choices?.Count ?? 0)
                || choices.Any(c => c.Length > RequestValidation.TextMaxLength))
            {
                validation.Add("choices", FieldErrorCodes.Invalid);
            }
            else if (answers.Any(a => !choices.Contains(a, StringComparer.OrdinalIgnoreCase)))
            {
                validation.Add("answers", FieldErrorCodes.Invalid);
            }
        }
        else if (request.Choices is { Count: > 0 })
        {
            validation.Add("choices", FieldErrorCodes.Invalid);
        }

        if (type == ExerciseType.Translation)
        {
            validation.Defined("direction", request.Direction);
        }
        else if (request.Direction is not null)
        {
            validation.Add("direction", FieldErrorCodes.Invalid);
        }

        if (type == ExerciseType.FillBlank && !string.IsNullOrWhiteSpace(request.Prompt) && CountBlanks(request.Prompt) != 1)
        {
            validation.Add("prompt", FieldErrorCodes.Invalid);
        }

        if (type == ExerciseType.Reorder && answers.Count > 0 && Words(answers[0]).Count < 2)
        {
            validation.Add("answers", FieldErrorCodes.Invalid);
        }

        return versionRequired ? validation.Present("version", request.Version) : validation;
    }

    /// <summary>Mots d'une phrase à remettre dans l'ordre.</summary>
    internal static IReadOnlyList<string> Words(string sentence)
        => sentence.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static int CountBlanks(string prompt)
    {
        var count = 0;
        for (var i = prompt.IndexOf(Blank, StringComparison.Ordinal); i >= 0; i = prompt.IndexOf(Blank, i + Blank.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    private static List<string> Clean(IReadOnlyList<string>? values)
        => values?.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()).ToList() ?? [];

    private async Task<ApiResponse<ExerciseDto>?> CheckAsync(SaveExerciseRequest request, Guid? exceptId, CancellationToken ct)
    {
        var validation = Validate(request, exceptId is not null);
        if (!validation.IsValid)
        {
            return validation.ToFailure<ExerciseDto>();
        }

        if (!await db.Themes.AnyAsync(t => t.Id == request.ThemeId, ct))
        {
            return ApiResponse<ExerciseDto>.Fail(ContentErrorCodes.ParentNotFound);
        }

        var itemIds = (request.ItemIds ?? []).Distinct().ToList();
        if (itemIds.Count > 0 && await db.Items.CountAsync(i => itemIds.Contains(i.Id) && i.ThemeId == request.ThemeId, ct) != itemIds.Count)
        {
            validation.Add("item_ids", FieldErrorCodes.Invalid);
        }

        if (request.LessonId is { } lessonId
            && !await db.Lessons.AnyAsync(l => l.Id == lessonId && l.ThemeId == request.ThemeId && l.Level == request.Level, ct))
        {
            validation.Add("lesson_id", FieldErrorCodes.Invalid);
        }

        if (!validation.IsValid)
        {
            return validation.ToFailure<ExerciseDto>();
        }

        var pattern = TextMatching.Literal(request.Prompt!.Trim());
        var taken = await db.Exercises.AnyAsync(
            e => e.ThemeId == request.ThemeId && e.Level == request.Level && e.Type == request.Type && e.Id != exceptId
                 && EF.Functions.ILike(e.Prompt, pattern, TextMatching.EscapeCharacter),
            ct);

        return taken ? ApiResponse<ExerciseDto>.Fail(ContentErrorCodes.NameTaken) : null;
    }

    private static void Apply(Exercise exercise, SaveExerciseRequest request)
    {
        exercise.Level = request.Level!.Value;
        exercise.Type = request.Type!.Value;
        exercise.Direction = request.Type == ExerciseType.Translation ? request.Direction : null;
        exercise.Prompt = RequestValidation.Clean(request.Prompt!);
        exercise.PromptTranslation = RequestValidation.CleanOptional(request.PromptTranslation);
        exercise.Choices = Clean(request.Choices);
        exercise.Answers = Clean(request.Answers);
        exercise.Explanation = RequestValidation.CleanOptional(request.Explanation);
        (exercise.ImageUrl, exercise.ImageCredit) = RequestValidation.CleanImage(request.ImageUrl, request.ImageCredit);
        exercise.ItemIds = (request.ItemIds ?? []).Distinct().ToList();
        exercise.LessonId = request.LessonId;
    }

    private async Task<ApiResponse<ExerciseDto>> SaveAndReturnAsync(Guid id, CancellationToken ct)
        => await db.TrySaveAsync(ct) switch
        {
            ContentWrites.Outcome.ConcurrentUpdate => ApiResponse<ExerciseDto>.Fail(ContentErrorCodes.ConcurrentUpdate),
            ContentWrites.Outcome.UniqueViolation => ApiResponse<ExerciseDto>.Fail(ContentErrorCodes.NameTaken),
            _ => await GetAsync(id, ct),
        };
}
