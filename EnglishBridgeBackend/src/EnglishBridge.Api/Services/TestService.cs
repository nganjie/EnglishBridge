using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

public sealed class TestService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    IQuestionBuilder builder,
    IQuestionGrader grader,
    IFsrsScheduler fsrs,
    IPlacementService placement,
    IOptions<TestsOptions> testsOptions,
    IOptions<LearningOptions> learningOptions,
    TimeProvider clock) : ITestService
{
    /// <summary>Mauvaises réponses possibles des QCM, prises au même niveau (le même thème d'abord).</summary>
    private const int DistractorPool = 200;
    private const int MaxHistoryPage = 50;

    public async Task<ApiResponse<ThemeTestStatusDto>> GetThemeStatusAsync(Guid themeId, CefrLevel? level, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<ThemeTestStatusDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (level is not { } lv || !Enum.IsDefined(lv))
        {
            return ApiResponse<ThemeTestStatusDto>.Fail(TestErrorCodes.InvalidRequest);
        }

        if (!await ActiveThemeExistsAsync(themeId, ct))
        {
            return ApiResponse<ThemeTestStatusDto>.Fail(ContentErrorCodes.NotFound);
        }

        return ApiResponse<ThemeTestStatusDto>.Ok(await StatusAsync(userId, themeId, lv, ct));
    }

    public async Task<ApiResponse<TestAttemptDto>> StartThemeTestAsync(Guid themeId, StartThemeTestRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<TestAttemptDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (request.Level is not { } level || !Enum.IsDefined(level))
        {
            return ApiResponse<TestAttemptDto>.Fail(TestErrorCodes.InvalidRequest);
        }

        if (!await ActiveThemeExistsAsync(themeId, ct))
        {
            return ApiResponse<TestAttemptDto>.Fail(ContentErrorCodes.NotFound);
        }

        var current = await Attempts(userId)
            .Where(r => r.Kind == TestKind.ThemeEnd && r.ThemeId == themeId && r.Level == level && r.CompletedAt == null)
            .OrderByDescending(r => r.StartedAt)
            .FirstOrDefaultAsync(ct);
        if (current is not null)
        {
            return ApiResponse<TestAttemptDto>.Ok(await ToDtoAsync(current, ct));
        }

        var status = await StatusAsync(userId, themeId, level, ct);
        if (!status.Available)
        {
            return ApiResponse<TestAttemptDto>.Fail(TestErrorCodes.NotAvailable);
        }

        var items = await ThemeItems(themeId, level).Select(i => new QuestionItem(i.Id, i.ThemeId, i.Level, i.English, i.French)).ToListAsync(ct);
        var exercises = await ValidatedExercises()
            .Where(e => e.ThemeId == themeId && e.Level == level)
            .Select(ToQuestionExercise)
            .ToListAsync(ct);
        var settings = testsOptions.Value;
        var questions = builder.BuildThemeTest(items, exercises, await DistractorsAsync(themeId, level, ct), settings.MaxQuestions, settings.MaxFreeExercises, Random.Shared);

        var attempt = NewAttempt(userId, TestKind.ThemeEnd, questions, themeId, level);
        db.TestResults.Add(attempt);
        await db.SaveChangesAsync(ct);
        return ApiResponse<TestAttemptDto>.Ok(await ToDtoAsync(attempt, ct));
    }

    public async Task<ApiResponse<TestAttemptDto>> GetAsync(Guid attemptId, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<TestAttemptDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var attempt = await Attempts(userId).AsNoTracking().FirstOrDefaultAsync(r => r.Id == attemptId, ct);
        return attempt is null
            ? ApiResponse<TestAttemptDto>.Fail(TestErrorCodes.NotFound)
            : ApiResponse<TestAttemptDto>.Ok(await ToDtoAsync(attempt, ct));
    }

    public async Task<ApiResponse<PaginatedResponse<TestHistoryEntryDto>>> GetHistoryAsync(int offset, int limit, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<PaginatedResponse<TestHistoryEntryDto>>.Fail(AuthErrorCodes.Unauthenticated);
        }

        offset = Math.Max(0, offset);
        limit = Math.Clamp(limit, 1, MaxHistoryPage);
        var finished = Attempts(userId).AsNoTracking()
            .Where(r => r.Kind == TestKind.ThemeEnd && r.CompletedAt != null && r.Score != null && r.ThemeId != null && r.Level != null);
        var total = await finished.CountAsync(ct);
        var data = await finished
            .OrderByDescending(r => r.CompletedAt)
            .Skip(offset)
            .Take(limit)
            .Join(db.Themes.IgnoreQueryFilters(), r => r.ThemeId, t => t.Id, (r, t) => new TestHistoryEntryDto(
                r.Id, t.Id, t.Name, r.Level!.Value, r.CompletedAt!.Value, r.Score!.Value, r.Passed))
            .ToListAsync(ct);
        return ApiResponse<PaginatedResponse<TestHistoryEntryDto>>.Ok(new PaginatedResponse<TestHistoryEntryDto>(new PageMeta(offset, limit, total), data));
    }

    public async Task<ApiResponse<AnswerQuestionDto>> AnswerAsync(Guid attemptId, int index, AnswerQuestionRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<AnswerQuestionDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var attempt = await Attempts(userId).FirstOrDefaultAsync(r => r.Id == attemptId, ct);
        if (attempt is null)
        {
            return ApiResponse<AnswerQuestionDto>.Fail(TestErrorCodes.NotFound);
        }

        if (attempt.CompletedAt is not null)
        {
            return ApiResponse<AnswerQuestionDto>.Fail(TestErrorCodes.AlreadyFinished);
        }

        if (index < 0 || index >= attempt.Questions.Count || request.Answer?.Length > RequestValidation.TextMaxLength)
        {
            return ApiResponse<AnswerQuestionDto>.Fail(TestErrorCodes.InvalidRequest);
        }

        var answers = attempt.Answers.ToList();
        answers[index] = string.IsNullOrWhiteSpace(request.Answer) ? null : request.Answer.Trim();
        attempt.Answers = answers;
        await db.SaveChangesAsync(ct);

        // Le mini-quiz corrige au fur et à mesure ; le test, seulement à la fin (Q4, Q7).
        var result = attempt.Kind == TestKind.SessionQuiz ? Grade(attempt, index) : null;
        return ApiResponse<AnswerQuestionDto>.Ok(new AnswerQuestionDto(index, result));
    }

    public async Task<ApiResponse<TestAttemptDto>> FinishAsync(Guid attemptId, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<TestAttemptDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var attempt = await Attempts(userId).FirstOrDefaultAsync(r => r.Id == attemptId, ct);
        if (attempt is null)
        {
            return ApiResponse<TestAttemptDto>.Fail(TestErrorCodes.NotFound);
        }

        if (attempt.CompletedAt is not null)
        {
            return ApiResponse<TestAttemptDto>.Fail(TestErrorCodes.AlreadyFinished);
        }

        var now = clock.GetUtcNow();
        var results = Enumerable.Range(0, attempt.Questions.Count).Select(i => Grade(attempt, i)).ToList();
        var correct = results.Count(r => r.Correct);
        attempt.Score = results.Count == 0 ? 0 : (int)Math.Round(correct * 100.0 / results.Count, MidpointRounding.AwayFromZero);
        attempt.Passed = attempt.Score >= testsOptions.Value.PassScore;
        attempt.CompletedAt = now;

        // Test de thème ou de niveau : les erreurs repartent en révision (Q9, P8). Le positionnement ne touche à aucune carte (P5).
        if (attempt.Kind is TestKind.ThemeEnd or TestKind.Level)
        {
            await SendBackToRevisionAsync(userId, attempt, results, now, ct);
        }

        await db.SaveChangesAsync(ct);
        if (attempt.Kind == TestKind.Placement)
        {
            await placement.SettleAsync(userId, ct);
        }
        return ApiResponse<TestAttemptDto>.Ok(await ToDtoAsync(attempt, ct));
    }

    public async Task<ApiResponse<TestAttemptDto>> StartQuizAsync(string? timeZone, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<TestAttemptDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var dayStart = StudyDay.Start(clock.GetUtcNow(), timeZone);
        var today = await DailyQuiz.TodayQuizzes(db, userId, dayStart).OrderByDescending(r => r.StartedAt).ToListAsync(ct);
        if (today.FirstOrDefault(r => r.CompletedAt is null) is { } current)
        {
            return ApiResponse<TestAttemptDto>.Ok(await ToDtoAsync(current, ct));
        }

        var settings = testsOptions.Value;
        var itemIds = await DailyQuiz.TodayItemIds(db, userId, dayStart).ToListAsync(ct);
        if (today.Count > 0 || itemIds.Count < settings.QuizMinItems)
        {
            return ApiResponse<TestAttemptDto>.Fail(TestErrorCodes.NotAvailable);
        }

        var items = await VisibleItems().Where(i => itemIds.Contains(i.Id))
            .Select(i => new QuestionItem(i.Id, i.ThemeId, i.Level, i.English, i.French))
            .ToListAsync(ct);
        var levels = items.Select(i => i.Level).Distinct().ToList();
        var exercises = await ValidatedExercises()
            .Where(e => e.ItemIds.Any(id => itemIds.Contains(id)))
            .Select(ToQuestionExercise)
            .ToListAsync(ct);
        var distractors = await VisibleItems()
            .Where(i => levels.Contains(i.Level))
            .OrderBy(i => i.Id)
            .Take(DistractorPool)
            .Select(i => new QuestionItem(i.Id, i.ThemeId, i.Level, i.English, i.French))
            .ToListAsync(ct);
        var questions = builder.BuildQuiz(items, exercises, distractors.Concat(items).DistinctBy(i => i.Id).ToList(), settings.QuizMinQuestions, settings.QuizMaxQuestions, Random.Shared);

        var attempt = NewAttempt(userId, TestKind.SessionQuiz, questions);
        db.TestResults.Add(attempt);
        await db.SaveChangesAsync(ct);
        return ApiResponse<TestAttemptDto>.Ok(await ToDtoAsync(attempt, ct));
    }

    public async Task<ApiResponse> SkipQuizAsync(string? timeZone, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse.Fail(AuthErrorCodes.Unauthenticated);
        }

        var now = clock.GetUtcNow();
        var dayStart = StudyDay.Start(now, timeZone);
        var today = await DailyQuiz.TodayQuizzes(db, userId, dayStart).ToListAsync(ct);
        if (today.Any(r => r.CompletedAt is not null))
        {
            return ApiResponse.Ok();
        }

        // Un mini-quiz commencé puis passé est clos tel quel ; sinon un passage vide marque le jour.
        var attempt = today.FirstOrDefault();
        if (attempt is null)
        {
            attempt = NewAttempt(userId, TestKind.SessionQuiz, []);
            db.TestResults.Add(attempt);
        }

        attempt.CompletedAt = now;
        await db.SaveChangesAsync(ct);
        return ApiResponse.Ok();
    }

    public async Task<ApiResponse<IReadOnlyList<LessonExerciseDto>>> GetLessonExercisesAsync(Guid lessonId, CancellationToken ct)
    {
        if (!await VisibleLessonAsync(lessonId, ct))
        {
            return ApiResponse<IReadOnlyList<LessonExerciseDto>>.Fail(ContentErrorCodes.NotFound);
        }

        return ApiResponse<IReadOnlyList<LessonExerciseDto>>.Ok(await DailyQuiz.LessonExercisesAsync(db, builder, lessonId, ct));
    }

    public async Task<ApiResponse<CheckExerciseDto>> CheckExerciseAsync(Guid exerciseId, CheckExerciseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var exercise = await ValidatedExercises()
            .Where(e => e.Id == exerciseId && e.Theme!.IsActive && e.Theme.Domain!.IsActive)
            .Select(ToQuestionExercise)
            .FirstOrDefaultAsync(ct);
        if (exercise is null)
        {
            return ApiResponse<CheckExerciseDto>.Fail(ContentErrorCodes.NotFound);
        }

        var question = builder.FromExercise(exercise, Random.Shared);
        return ApiResponse<CheckExerciseDto>.Ok(new CheckExerciseDto(grader.IsCorrect(question, request.Answer), question.Answers[0], question.Explanation));
    }

    /// <summary>Q9 : la carte qui correspond à chaque question ratée est notée « À revoir » (QCM → reconnaître, sinon produire).</summary>
    private async Task SendBackToRevisionAsync(Guid userId, TestResult attempt, List<QuestionResultDto> results, DateTimeOffset now, CancellationToken ct)
    {
        var targets = results
            .Where(r => !r.Correct)
            .SelectMany(r => attempt.Questions[r.Index].ItemIds.Select(id => (ItemId: id, Skill: attempt.Questions[r.Index].Format == QuestionFormat.Choice ? Skill.Recognize : Skill.Produce)))
            .Distinct()
            .ToList();
        if (targets.Count == 0)
        {
            return;
        }

        var itemIds = targets.Select(t => t.ItemId).Distinct().ToList();
        var cards = await db.ReviewCards.Where(c => c.UserId == userId && itemIds.Contains(c.ItemId)).ToListAsync(ct);
        foreach (var card in cards.Where(c => targets.Contains((c.ItemId, c.Skill))))
        {
            db.ReviewLogs.Add(fsrs.Apply(card, ReviewRating.Again, now, ReviewOrigin.Test));
        }
    }

    private async Task<ThemeTestStatusDto> StatusAsync(Guid userId, Guid themeId, CefrLevel level, CancellationToken ct)
    {
        var itemIds = await ThemeItems(themeId, level).Select(i => i.Id).ToListAsync(ct);
        var cards = await db.ReviewCards.AsNoTracking()
            .Where(c => c.UserId == userId && itemIds.Contains(c.ItemId) && (c.Skill == Skill.Recognize || c.Skill == Skill.Produce))
            .Select(c => new { c.ItemId, c.Stability })
            .ToListAsync(ct);
        var stabilities = cards.ToLookup(c => c.ItemId, c => c.Stability);
        var unseen = itemIds.Count(id => !stabilities.Contains(id));
        var acquired = itemIds.Count(id => CardReviews.StateOf(stabilities[id].ToList(), learningOptions.Value) is MasteryState.Acquired or MasteryState.Mastered);
        var acquiredPercent = itemIds.Count == 0 ? 0 : acquired * 100 / itemIds.Count;

        var attempts = await Attempts(userId).AsNoTracking()
            .Where(r => r.Kind == TestKind.ThemeEnd && r.ThemeId == themeId && r.Level == level)
            .OrderBy(r => r.StartedAt)
            .Select(r => new { r.Id, r.CompletedAt, r.Score, r.Passed })
            .ToListAsync(ct);
        var history = attempts
            .Where(a => a.CompletedAt is not null)
            .Select(a => new TestHistoryDto(a.Id, a.CompletedAt!.Value, a.Score ?? 0, a.Passed))
            .ToList();
        var passed = history.Any(h => h.Passed);

        return new ThemeTestStatusDto(
            themeId,
            level,
            itemIds.Count,
            unseen,
            itemIds.Count > 0 && unseen == 0,
            history.Count == 0 ? null : history.Max(h => h.Score),
            passed,
            acquiredPercent,
            passed && acquiredPercent >= testsOptions.Value.AcquiredShare,
            attempts.LastOrDefault(a => a.CompletedAt is null)?.Id,
            history);
    }

    private QuestionResultDto Grade(TestResult attempt, int index)
    {
        var question = attempt.Questions[index];
        var answer = attempt.Answers[index];
        return new QuestionResultDto(index, answer, grader.IsCorrect(question, answer), question.Answers[0], question.Explanation);
    }

    private async Task<TestAttemptDto> ToDtoAsync(TestResult attempt, CancellationToken ct)
    {
        var themeName = attempt.ThemeId is { } themeId
            ? await db.Themes.AsNoTracking().Where(t => t.Id == themeId).Select(t => t.Name).FirstOrDefaultAsync(ct)
            : null;
        var questions = attempt.Questions
            .Select((q, i) => new QuestionDto(i, q.Format, q.Source, q.Prompt, q.Hint, q.Options, q.ExerciseType, q.Direction, q.ImageUrl, q.ImageCredit))
            .ToList();
        var results = attempt.CompletedAt is null ? null : Enumerable.Range(0, attempt.Questions.Count).Select(i => Grade(attempt, i)).ToList();

        return new TestAttemptDto(
            attempt.Id,
            attempt.Kind,
            attempt.ThemeId,
            themeName,
            attempt.Level,
            questions,
            attempt.Answers,
            attempt.StartedAt,
            attempt.CompletedAt,
            attempt.Score,
            attempt.Passed,
            results);
    }

    internal TestResult NewAttempt(Guid userId, TestKind kind, IReadOnlyList<TestQuestion> questions, Guid? themeId = null, CefrLevel? level = null)
        => new()
        {
            UserId = userId,
            Kind = kind,
            ThemeId = themeId,
            Level = level,
            Questions = [.. questions],
            Answers = [.. questions.Select(_ => (string?)null)],
            StartedAt = clock.GetUtcNow(),
        };

    /// <summary>Mauvaises réponses possibles : éléments validés du même niveau, ceux du thème d'abord.</summary>
    internal async Task<List<QuestionItem>> DistractorsAsync(Guid themeId, CefrLevel level, CancellationToken ct)
        => await VisibleItems()
            .Where(i => i.Level == level)
            .OrderBy(i => i.ThemeId == themeId ? 0 : 1).ThenBy(i => i.Id)
            .Take(DistractorPool)
            .Select(i => new QuestionItem(i.Id, i.ThemeId, i.Level, i.English, i.French))
            .ToListAsync(ct);

    internal IQueryable<Exercise> ValidatedExercises()
        => db.Exercises.AsNoTracking().Where(e => e.Status == ContentStatus.Validated);

    internal static readonly System.Linq.Expressions.Expression<Func<Exercise, QuestionExercise>> ToQuestionExercise = e => new QuestionExercise(
        e.Id, e.Type, e.Direction, e.Prompt, e.PromptTranslation, e.Choices, e.Answers, e.Explanation, e.ItemIds, e.ImageUrl, e.ImageCredit);

    private IQueryable<TestResult> Attempts(Guid userId) => db.TestResults.Where(r => r.UserId == userId);

    private IQueryable<Item> VisibleItems()
        => db.Items.AsNoTracking().Where(i => i.Status == ContentStatus.Validated && i.Theme!.IsActive && i.Theme.Domain!.IsActive);

    private IQueryable<Item> ThemeItems(Guid themeId, CefrLevel level)
        => VisibleItems().Where(i => i.ThemeId == themeId && i.Level == level);

    private Task<bool> VisibleLessonAsync(Guid lessonId, CancellationToken ct)
        => db.Lessons.AnyAsync(l => l.Id == lessonId && l.Status == ContentStatus.Validated && l.Theme!.IsActive && l.Theme.Domain!.IsActive, ct);

    private Task<bool> ActiveThemeExistsAsync(Guid themeId, CancellationToken ct)
        => db.Themes.AnyAsync(t => t.Id == themeId && t.IsActive && t.Domain!.IsActive, ct);
}
