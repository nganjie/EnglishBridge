using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Tests;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class TestServiceTests(TestDatabaseFixture database)
{
    private static readonly string[] English = ["mother", "father", "sister", "brother"];
    private static readonly string[] French = ["mère", "père", "sœur", "frère"];

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 1, 5, 10, 0, 0, TimeSpan.Zero));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Status_Unavailable_UntilEveryItemIsSeen()
    {
        var (user, theme, items) = await SetupAsync();
        await SeeAsync(user, items.Take(3));

        var before = (await Service(user).GetThemeStatusAsync(theme.Id, CefrLevel.A1, Ct)).Data!;
        var refused = await Service(user).StartThemeTestAsync(theme.Id, new StartThemeTestRequest(CefrLevel.A1), Ct);
        await SeeAsync(user, items.Skip(3));
        var after = (await Service(user).GetThemeStatusAsync(theme.Id, CefrLevel.A1, Ct)).Data!;

        (before.ItemCount, before.Unseen, before.Available).ShouldBe((4, 1, false));
        refused.ErrorCode.ShouldBe(TestErrorCodes.NotAvailable);
        (after.Unseen, after.Available, after.BestScore, after.Passed, after.Validated).ShouldBe((0, true, (int?)null, false, false));
        (await Service(user).GetThemeStatusAsync(Guid.NewGuid(), CefrLevel.A1, Ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
    }

    [Fact]
    public async Task Start_ComposesOneQuestionPerItem_AndResumesTheAttemptInProgress()
    {
        var (user, theme, items) = await SetupAsync();
        await SeeAsync(user, items);

        var first = (await Service(user).StartThemeTestAsync(theme.Id, new StartThemeTestRequest(CefrLevel.A1), Ct)).Data!;
        await Service(user).AnswerAsync(first.Id, 0, new AnswerQuestionRequest("x"), Ct);
        var again = (await Service(user).StartThemeTestAsync(theme.Id, new StartThemeTestRequest(CefrLevel.A1), Ct)).Data!;
        var status = (await Service(user).GetThemeStatusAsync(theme.Id, CefrLevel.A1, Ct)).Data!;

        first.Questions.Count.ShouldBe(4);
        first.Questions.Select(q => q.Index).ShouldBe([0, 1, 2, 3]);
        (first.Kind, first.ThemeName, first.Results).ShouldBe((TestKind.ThemeEnd, theme.Name, (IReadOnlyList<QuestionResultDto>?)null));
        again.Id.ShouldBe(first.Id);
        again.Answers[0].ShouldBe("x");
        status.InProgressId.ShouldBe(first.Id);
    }

    [Fact]
    public async Task Answer_RefusesBadIndex_OtherLearner_AndFinishedAttempt()
    {
        var (user, theme, items) = await SetupAsync();
        await SeeAsync(user, items);
        var stranger = await LearnerAsync();
        var attempt = (await Service(user).StartThemeTestAsync(theme.Id, new StartThemeTestRequest(CefrLevel.A1), Ct)).Data!;

        (await Service(user).AnswerAsync(attempt.Id, 4, new AnswerQuestionRequest("x"), Ct)).ErrorCode.ShouldBe(TestErrorCodes.InvalidRequest);
        (await Service(stranger).AnswerAsync(attempt.Id, 0, new AnswerQuestionRequest("x"), Ct)).ErrorCode.ShouldBe(TestErrorCodes.NotFound);
        (await Service(stranger).GetAsync(attempt.Id, Ct)).ErrorCode.ShouldBe(TestErrorCodes.NotFound);
        (await Service(user).AnswerAsync(attempt.Id, 0, new AnswerQuestionRequest("x"), Ct)).Data!.Result.ShouldBeNull();
        await Service(user).FinishAsync(attempt.Id, Ct);
        (await Service(user).AnswerAsync(attempt.Id, 0, new AnswerQuestionRequest("x"), Ct)).ErrorCode.ShouldBe(TestErrorCodes.AlreadyFinished);
        (await Service(user).FinishAsync(attempt.Id, Ct)).ErrorCode.ShouldBe(TestErrorCodes.AlreadyFinished);
    }

    [Fact]
    public async Task Finish_AllCorrect_PassesAndValidatesWhenItemsAreAcquired()
    {
        var (user, theme, items) = await SetupAsync();
        await SeeAsync(user, items, stability: 10);
        var attempt = (await Service(user).StartThemeTestAsync(theme.Id, new StartThemeTestRequest(CefrLevel.A1), Ct)).Data!;
        await AnswerAllAsync(user, attempt.Id, correct: _ => true);

        var result = (await Service(user).FinishAsync(attempt.Id, Ct)).Data!;
        var status = (await Service(user).GetThemeStatusAsync(theme.Id, CefrLevel.A1, Ct)).Data!;

        (result.Score, result.Passed).ShouldBe(((int?)100, true));
        result.Results!.ShouldAllBe(r => r.Correct);
        (status.BestScore, status.Passed, status.AcquiredPercent, status.Validated, status.InProgressId).ShouldBe(((int?)100, true, 100, true, (Guid?)null));
        await using var context = database.CreateContext();
        (await context.ReviewLogs.CountAsync(l => context.ReviewCards.Any(c => c.Id == l.CardId && c.UserId == user.Id), Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Finish_Passed_ButItemsStillLearning_IsNotValidated()
    {
        var (user, theme, items) = await SetupAsync();
        await SeeAsync(user, items, stability: 1);
        var attempt = (await Service(user).StartThemeTestAsync(theme.Id, new StartThemeTestRequest(CefrLevel.A1), Ct)).Data!;
        await AnswerAllAsync(user, attempt.Id, correct: _ => true);

        await Service(user).FinishAsync(attempt.Id, Ct);
        var status = (await Service(user).GetThemeStatusAsync(theme.Id, CefrLevel.A1, Ct)).Data!;

        (status.Passed, status.AcquiredPercent, status.Validated).ShouldBe((true, 0, false));
    }

    [Fact]
    public async Task Finish_FailedItems_GoBackToRevision_OutsideTheDailyQuota()
    {
        var (user, theme, items) = await SetupAsync();
        await SeeAsync(user, items, stability: 10);
        var attempt = (await Service(user).StartThemeTestAsync(theme.Id, new StartThemeTestRequest(CefrLevel.A1), Ct)).Data!;
        // Question 0 fausse, question 1 sans réponse, les autres justes.
        await AnswerAllAsync(user, attempt.Id, correct: index => index >= 2, skip: index => index == 1);

        var result = (await Service(user).FinishAsync(attempt.Id, Ct)).Data!;

        (result.Score, result.Passed).ShouldBe(((int?)50, false));
        result.Results![0].Correct.ShouldBeFalse();
        result.Results[1].Answer.ShouldBeNull();
        await using var context = database.CreateContext();
        var snapshot = await context.TestResults.AsNoTracking().SingleAsync(r => r.Id == attempt.Id, Ct);
        var failed = snapshot.Questions.Take(2).Select(q => (q.ItemIds[0], q.Format == QuestionFormat.Choice ? Skill.Recognize : Skill.Produce)).ToList();
        var cards = await context.ReviewCards.AsNoTracking().Where(c => c.UserId == user.Id).ToListAsync(Ct);
        var logs = await context.ReviewLogs.AsNoTracking().Where(l => cards.Select(c => c.Id).Contains(l.CardId)).ToListAsync(Ct);
        logs.Count.ShouldBe(2);
        logs.ShouldAllBe(l => l.Origin == ReviewOrigin.Test && l.Rating == ReviewRating.Again);
        logs.Select(l => cards.Single(c => c.Id == l.CardId)).Select(c => (c.ItemId, c.Skill)).ShouldBe(failed, ignoreOrder: true);
        cards.Where(c => logs.Any(l => l.CardId == c.Id)).ShouldAllBe(c => c.State == CardState.Relearning && c.Lapses == 1);

        var session = new StudySessionService(
            database.CreateContext(),
            Actor(user),
            new FsrsScheduler(),
            new AnswerChecker(),
            new QuestionBuilder(),
            OptionsFactory.Create(new LearningOptions()),
            OptionsFactory.Create(new TestsOptions()),
            clock);
        (await session.GetAsync(null, Ct)).Data!.Counts.Reviewed.ShouldBe(0);
    }

    [Fact]
    public async Task Retake_BestScoreCounts_AndHistoryIsKept()
    {
        var (user, theme, items) = await SetupAsync();
        await SeeAsync(user, items, stability: 10);
        var first = (await Service(user).StartThemeTestAsync(theme.Id, new StartThemeTestRequest(CefrLevel.A1), Ct)).Data!;
        await AnswerAllAsync(user, first.Id, correct: _ => true);
        await Service(user).FinishAsync(first.Id, Ct);
        clock.Advance(TimeSpan.FromHours(1));
        var second = (await Service(user).StartThemeTestAsync(theme.Id, new StartThemeTestRequest(CefrLevel.A1), Ct)).Data!;
        await Service(user).FinishAsync(second.Id, Ct);

        var status = (await Service(user).GetThemeStatusAsync(theme.Id, CefrLevel.A1, Ct)).Data!;

        second.Id.ShouldNotBe(first.Id);
        (status.BestScore, status.Passed).ShouldBe(((int?)100, true));
        status.History.Select(h => h.Score).ShouldBe([100, 0]);
    }

    [Fact]
    public async Task Quiz_OnTodaysItems_CorrectedImmediately_ThenNotProposedAgain()
    {
        var (user, _, items) = await SetupAsync();
        var outsider = await LearnerAsync();
        await SeeAsync(user, items.Take(3), createdToday: true);

        (await Service(outsider).StartQuizAsync(null, Ct)).ErrorCode.ShouldBe(TestErrorCodes.NotAvailable);
        var quiz = (await Service(user).StartQuizAsync(null, Ct)).Data!;
        var again = (await Service(user).StartQuizAsync(null, Ct)).Data!;
        await using (var context = database.CreateContext())
        {
            var snapshot = await context.TestResults.AsNoTracking().SingleAsync(r => r.Id == quiz.Id, Ct);
            snapshot.Questions.SelectMany(q => q.ItemIds).Distinct().ShouldBe(items.Take(3).Select(i => i.Id), ignoreOrder: true);
            var answer = (await Service(user).AnswerAsync(quiz.Id, 0, new AnswerQuestionRequest(snapshot.Questions[0].Answers[0]), Ct)).Data!;
            answer.Result!.Correct.ShouldBeTrue();
        }

        var finished = (await Service(user).FinishAsync(quiz.Id, Ct)).Data!;

        (quiz.Kind, quiz.Questions.Count, again.Id).ShouldBe((TestKind.SessionQuiz, 5, quiz.Id));
        finished.Score.ShouldBe(20);
        (await Service(user).StartQuizAsync(null, Ct)).ErrorCode.ShouldBe(TestErrorCodes.NotAvailable);
        await using var check = database.CreateContext();
        (await check.ReviewLogs.CountAsync(l => check.ReviewCards.Any(c => c.Id == l.CardId && c.UserId == user.Id), Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Quiz_Skipped_IsNotProposedAgainToday()
    {
        var (user, _, items) = await SetupAsync();
        await SeeAsync(user, items.Take(3), createdToday: true);

        (await Service(user).SkipQuizAsync(null, Ct)).Success.ShouldBeTrue();

        (await Service(user).StartQuizAsync(null, Ct)).ErrorCode.ShouldBe(TestErrorCodes.NotAvailable);
    }

    [Fact]
    public async Task LessonExercises_OnlyValidated_AndCheckedWithoutSaving()
    {
        var (user, theme, _) = await SetupAsync();
        var lesson = await ContentSamples.AddLessonAsync(database, theme.Id, CefrLevel.A1, Ct);
        var draftLesson = await ContentSamples.AddLessonAsync(database, theme.Id, CefrLevel.A1, Ct, ContentStatus.PendingReview);
        var exercise = await ContentSamples.AddExerciseAsync(database, theme.Id, Ct, lessonId: lesson.Id, prompt: "She is my ___.", answers: ["aunt"]);
        var draft = await ContentSamples.AddExerciseAsync(database, theme.Id, Ct, ContentStatus.PendingReview, lessonId: lesson.Id);

        var list = (await Service(user).GetLessonExercisesAsync(lesson.Id, Ct)).Data!;
        var right = (await Service(user).CheckExerciseAsync(exercise.Id, new CheckExerciseRequest("Aunt"), Ct)).Data!;
        var wrong = (await Service(user).CheckExerciseAsync(exercise.Id, new CheckExerciseRequest("uncle"), Ct)).Data!;

        list.ShouldHaveSingleItem().Question.Prompt.ShouldBe("She is my ___.");
        (right.Correct, wrong.Correct, wrong.Expected, wrong.Explanation).ShouldBe((true, false, "aunt", "Explication."));
        (await Service(user).CheckExerciseAsync(draft.Id, new CheckExerciseRequest("aunt"), Ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
        (await Service(user).GetLessonExercisesAsync(draftLesson.Id, Ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
    }

    private async Task AnswerAllAsync(User user, Guid attemptId, Func<int, bool> correct, Func<int, bool>? skip = null)
    {
        await using var context = database.CreateContext();
        var snapshot = await context.TestResults.AsNoTracking().SingleAsync(r => r.Id == attemptId, Ct);
        for (var i = 0; i < snapshot.Questions.Count; i++)
        {
            if (skip?.Invoke(i) == true)
            {
                continue;
            }

            var answer = correct(i) ? snapshot.Questions[i].Answers[0] : "certainly wrong";
            (await Service(user).AnswerAsync(attemptId, i, new AnswerQuestionRequest(answer), Ct)).Success.ShouldBeTrue();
        }
    }

    private async Task<(User User, Theme Theme, List<Item> Items)> SetupAsync()
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var items = English.Select(e => ContentSamples.NewItem(theme.Id, e)).ToList();
        for (var i = 0; i < items.Count; i++)
        {
            items[i].French = French[i];
        }

        context.Items.AddRange(items);
        context.Items.Add(ContentSamples.NewItem(theme.Id, "draft", status: ContentStatus.PendingReview));
        await context.SaveChangesAsync(Ct);
        return (user, theme, items);
    }

    /// <summary>Élément vu : ses cartes reconnaître et produire en Review avec la stabilité donnée, et une carte écouter jamais notée.</summary>
    private async Task SeeAsync(User user, IEnumerable<Item> items, double stability = 3, bool createdToday = false)
    {
        await using var context = database.CreateContext();
        foreach (var item in items)
        {
            foreach (var skill in new[] { Skill.Recognize, Skill.Produce })
            {
                context.ReviewCards.Add(new ReviewCard
                {
                    UserId = user.Id,
                    ItemId = item.Id,
                    Skill = skill,
                    State = CardState.Review,
                    Stability = stability,
                    Difficulty = 5,
                    Due = clock.GetUtcNow().AddDays(stability),
                    LastReview = clock.GetUtcNow().AddDays(-1),
                    Reps = 3,
                    CreatedAt = createdToday ? clock.GetUtcNow() : clock.GetUtcNow().AddDays(-10),
                });
            }

            // Carte « écouter » encore fragile : elle ne compte pas dans l'état de l'élément (spec revision-a-la-demande, A7).
            context.ReviewCards.Add(new ReviewCard
            {
                UserId = user.Id,
                ItemId = item.Id,
                Skill = Skill.Listen,
                State = CardState.Learning,
                Step = 0,
                Due = clock.GetUtcNow().AddDays(30),
                CreatedAt = createdToday ? clock.GetUtcNow() : clock.GetUtcNow().AddDays(-10),
            });
        }

        await context.SaveChangesAsync(Ct);
    }

    private async Task<User> LearnerAsync()
    {
        await using var context = database.CreateContext();
        return await AccountSamples.CreateUserAsync(context, Ct);
    }

    private static TestActor Actor(User user) => new(ActorType.User, user.Id);

    private TestService Service(User user)
        => new(
            database.CreateContext(),
            Actor(user),
            new QuestionBuilder(),
            new QuestionGrader(new AnswerChecker()),
            new FsrsScheduler(),
            new PlacementService(database.CreateContext(), Actor(user), new QuestionBuilder(), OptionsFactory.Create(new TestsOptions()), clock),
            OptionsFactory.Create(new TestsOptions()),
            OptionsFactory.Create(new LearningOptions()),
            clock);
}
