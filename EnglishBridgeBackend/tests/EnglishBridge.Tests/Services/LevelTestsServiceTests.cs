using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services;
using EnglishBridge.Entities.Data;
using TestResult = EnglishBridge.Entities.Data.TestResult;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Tests;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace EnglishBridge.Tests.Services;

/// <summary>
/// Positionnement, tests de niveau et porte de la session (spec tests-positionnement-niveau). Ces règles portent sur
/// tout le contenu validé : la classe a sa propre base, vidée de son contenu avant chaque test.
/// </summary>
public sealed class LevelTestsServiceTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncLifetime
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 1, 5, 10, 0, 0, TimeSpan.Zero));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await using var context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("TRUNCATE domains, test_results CASCADE", Ct);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Placement_ClimbsWhilePassing_SkipsThinLevels_StopsAtTheFirstFailedStep()
    {
        var user = await LearnerAsync();
        await ThemeAsync(CefrLevel.A1, 12);
        await ThemeAsync(CefrLevel.A2, 5);
        await ThemeAsync(CefrLevel.B1, 2);
        await ThemeAsync(CefrLevel.B2, 5);

        (await Placement(user).GetAsync(Ct)).Data!.Status.ShouldBe(PlacementStatus.None);
        var first = (await Placement(user).StartAsync(new StartPlacementRequest(), Ct)).Data!;
        var a1 = (await Tests(user).GetAsync(first.AttemptId!.Value, Ct)).Data!;
        (a1.Kind, a1.Level, a1.Questions.Count).ShouldBe((TestKind.Placement, (CefrLevel?)CefrLevel.A1, 10));
        (await Placement(user).StartAsync(new StartPlacementRequest(), Ct)).Data!.AttemptId.ShouldBe(a1.Id);

        await AnswerAllAsync(user, a1.Id, correct: true);
        var between = (await Placement(user).GetAsync(Ct)).Data!;
        (between.Status, between.AttemptId, between.Result).ShouldBe((PlacementStatus.InProgress, (Guid?)null, (CefrLevel?)null));

        var second = (await Placement(user).StartAsync(new StartPlacementRequest(), Ct)).Data!;
        second.Steps.Select(s => s.Level).ShouldBe([CefrLevel.A1, CefrLevel.A2]);
        await AnswerAllAsync(user, second.AttemptId!.Value, correct: true);

        // B1 n'a que 2 éléments : sauté.
        var third = (await Placement(user).StartAsync(new StartPlacementRequest(), Ct)).Data!;
        third.Steps[^1].Level.ShouldBe(CefrLevel.B2);
        await AnswerAllAsync(user, third.AttemptId!.Value, correct: false);

        var done = (await Placement(user).GetAsync(Ct)).Data!;
        (done.Status, done.Result).ShouldBe((PlacementStatus.Done, (CefrLevel?)CefrLevel.B2));
        done.Steps.Select(s => (s.Level, s.Passed)).ShouldBe([(CefrLevel.A1, true), (CefrLevel.A2, true), (CefrLevel.B2, false)]);
        await using var check = database.CreateContext();
        (await check.Users.SingleAsync(u => u.Id == user.Id, Ct)).StartingLevel.ShouldBe(CefrLevel.B2);
        (await check.ReviewCards.AnyAsync(c => c.UserId == user.Id, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Placement_AllPassed_TakesTheLevelAbove_AndRestartAbandonsTheStepInProgress()
    {
        var user = await LearnerAsync();
        await ThemeAsync(CefrLevel.A1, 4);

        var run = (await Placement(user).StartAsync(new StartPlacementRequest(), Ct)).Data!;
        await AnswerAllAsync(user, run.AttemptId!.Value, correct: true);
        (await Placement(user).GetAsync(Ct)).Data!.Result.ShouldBe(CefrLevel.A2);

        var again = (await Placement(user).StartAsync(new StartPlacementRequest(), Ct)).Data!;
        again.Steps.Count.ShouldBe(1);
        again.AttemptId.ShouldNotBe(run.AttemptId);
        var restarted = (await Placement(user).StartAsync(new StartPlacementRequest(Restart: true), Ct)).Data!;
        restarted.Steps.Count.ShouldBe(1);
        restarted.AttemptId.ShouldNotBe(again.AttemptId);
        await using var check = database.CreateContext();
        (await check.TestResults.SingleAsync(r => r.Id == again.AttemptId, Ct)).CompletedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task Placement_WithoutEnoughContent_IsNotAvailable()
    {
        var user = await LearnerAsync();
        await ThemeAsync(CefrLevel.A1, 3);

        (await Placement(user).GetAsync(Ct)).Data!.Available.ShouldBeFalse();
        (await Placement(user).StartAsync(new StartPlacementRequest(), Ct)).ErrorCode.ShouldBe(TestErrorCodes.NotAvailable);
    }

    [Fact]
    public async Task LevelTest_OpensWhenEveryThemeIsValidated_CoversEachTheme_AndSendsMistakesBack()
    {
        var user = await LearnerAsync();
        var (family, familyItems) = await ThemeAsync(CefrLevel.A1, 20);
        var (food, foodItems) = await ThemeAsync(CefrLevel.A1, 20);
        await SeeAsync(user, familyItems.Concat(foodItems));
        await ThemePassedAsync(user, family.Id);

        var before = (await Levels(user).StatusesAsync(user.Id, Ct)).Single(s => s.Level == CefrLevel.A1);
        (before.ThemeCount, before.ValidatedThemes, before.Available).ShouldBe((2, 1, false));
        (await Levels(user).StartLevelTestAsync(CefrLevel.A1, Ct)).ErrorCode.ShouldBe(TestErrorCodes.NotAvailable);

        await ThemePassedAsync(user, food.Id);
        var test = (await Levels(user).StartLevelTestAsync(CefrLevel.A1, Ct)).Data!;
        (test.Kind, test.Level, test.Questions.Count).ShouldBe((TestKind.Level, (CefrLevel?)CefrLevel.A1, 30));
        await using (var snapshot = database.CreateContext())
        {
            var asked = (await snapshot.TestResults.SingleAsync(r => r.Id == test.Id, Ct)).Questions.SelectMany(q => q.ItemIds).ToHashSet();
            familyItems.ShouldContain(i => asked.Contains(i.Id));
            foodItems.ShouldContain(i => asked.Contains(i.Id));
        }

        (await Levels(user).StartLevelTestAsync(CefrLevel.A1, Ct)).Data!.Id.ShouldBe(test.Id);
        await AnswerAllAsync(user, test.Id, correct: false);
        await using (var check = database.CreateContext())
        {
            (await check.ReviewLogs.CountAsync(l => l.Origin == ReviewOrigin.Test && l.Rating == ReviewRating.Again && check.ReviewCards.Any(c => c.Id == l.CardId && c.UserId == user.Id), Ct)).ShouldBe(30);
        }

        var retake = (await Levels(user).StartLevelTestAsync(CefrLevel.A1, Ct)).Data!;
        await AnswerAllAsync(user, retake.Id, correct: true);
        var after = (await Levels(user).StatusesAsync(user.Id, Ct)).Single(s => s.Level == CefrLevel.A1);
        (after.Passed, after.BestScore).ShouldBe((true, (int?)100));
        (await Levels(user).ValidatedLevelsAsync(user.Id, Ct)).ShouldBe([CefrLevel.A1]);
    }

    [Fact]
    public async Task LevelTest_BelowTheStartingLevel_IsNotOffered()
    {
        var user = await LearnerAsync(CefrLevel.B1);
        await ThemeAsync(CefrLevel.A1, 4);

        var a1 = (await Levels(user).StatusesAsync(user.Id, Ct)).Single(s => s.Level == CefrLevel.A1);
        (a1.BelowStart, a1.Available).ShouldBe((true, false));
        (await Levels(user).StartLevelTestAsync(CefrLevel.A1, Ct)).ErrorCode.ShouldBe(TestErrorCodes.NotAvailable);
        (await Levels(user).StartLevelTestAsync((CefrLevel)42, Ct)).ErrorCode.ShouldBe(TestErrorCodes.InvalidRequest);
    }

    [Fact]
    public async Task Session_WaitsForTheLevelTest_BeforeTheNextLevel_ButTheChosenThemeGoesFirst()
    {
        var user = await LearnerAsync();
        var (_, a1) = await ThemeAsync(CefrLevel.A1, 1);
        var (a2Theme, a2) = await ThemeAsync(CefrLevel.A2, 1);

        (await SessionAsync(user)).Step.Item!.Id.ShouldBe(a1[0].Id);
        await SeeAsync(user, a1);

        var locked = await SessionAsync(user);
        (locked.Step.Kind, locked.LockedLevel, locked.Counts.NewRemaining).ShouldBe((StudyStepKind.Done, (CefrLevel?)CefrLevel.A1, 0));

        await using (var context = database.CreateContext())
        {
            context.LearningFocus.Add(new LearningFocus { UserId = user.Id, ThemeId = a2Theme.Id, Level = CefrLevel.A2, UpdatedAt = clock.GetUtcNow() });
            await context.SaveChangesAsync(Ct);
        }

        var focused = await SessionAsync(user);
        (focused.Step.Item!.Id, focused.Counts.NewRemaining, focused.LockedLevel).ShouldBe((a2[0].Id, 1, (CefrLevel?)null));

        await using (var context = database.CreateContext())
        {
            await context.LearningFocus.Where(f => f.UserId == user.Id).ExecuteDeleteAsync(Ct);
            context.TestResults.Add(new TestResult { UserId = user.Id, Kind = TestKind.Level, Level = CefrLevel.A1, Score = 90, Passed = true, StartedAt = clock.GetUtcNow(), CompletedAt = clock.GetUtcNow() });
            await context.SaveChangesAsync(Ct);
        }

        (await SessionAsync(user)).Step.Item!.Id.ShouldBe(a2[0].Id);
    }

    [Fact]
    public async Task Session_SkipsEverythingBelowTheStartingLevel()
    {
        var user = await LearnerAsync(CefrLevel.A2);
        await ThemeAsync(CefrLevel.A1, 1);
        var (_, a2) = await ThemeAsync(CefrLevel.A2, 1);

        var session = await SessionAsync(user);
        (session.Step.Item!.Id, session.Counts.NewRemaining).ShouldBe((a2[0].Id, 1));
    }

    private async Task<(Theme Theme, List<Item> Items)> ThemeAsync(CefrLevel level, int count)
    {
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var items = Enumerable.Range(0, count).Select(i =>
        {
            var item = ContentSamples.NewItem(theme.Id, $"word{i} {Guid.NewGuid():N}");
            item.Level = level;
            item.French = $"mot{i} {Guid.NewGuid():N}";
            return item;
        }).ToList();
        context.Items.AddRange(items);
        await context.SaveChangesAsync(Ct);
        return (theme, items);
    }

    /// <summary>Éléments vus et bien sus : cartes reconnaître et produire stables.</summary>
    private async Task SeeAsync(User user, IEnumerable<Item> items)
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
                    Stability = 60,
                    Difficulty = 5,
                    Due = clock.GetUtcNow().AddDays(60),
                    LastReview = clock.GetUtcNow().AddDays(-1),
                    Reps = 3,
                    CreatedAt = clock.GetUtcNow().AddDays(-10),
                });
            }
        }

        await context.SaveChangesAsync(Ct);
    }

    private async Task ThemePassedAsync(User user, Guid themeId)
    {
        await using var context = database.CreateContext();
        context.TestResults.Add(new TestResult
        {
            UserId = user.Id,
            Kind = TestKind.ThemeEnd,
            ThemeId = themeId,
            Level = CefrLevel.A1,
            Score = 90,
            Passed = true,
            StartedAt = clock.GetUtcNow(),
            CompletedAt = clock.GetUtcNow(),
        });
        await context.SaveChangesAsync(Ct);
    }

    private async Task AnswerAllAsync(User user, Guid attemptId, bool correct)
    {
        await using (var context = database.CreateContext())
        {
            var snapshot = await context.TestResults.AsNoTracking().SingleAsync(r => r.Id == attemptId, Ct);
            for (var i = 0; i < snapshot.Questions.Count; i++)
            {
                var answer = correct ? snapshot.Questions[i].Answers[0] : "certainly wrong";
                (await Tests(user).AnswerAsync(attemptId, i, new AnswerQuestionRequest(answer), Ct)).Success.ShouldBeTrue();
            }
        }

        (await Tests(user).FinishAsync(attemptId, Ct)).Success.ShouldBeTrue();
    }

    private async Task<User> LearnerAsync(CefrLevel start = CefrLevel.A1)
    {
        await using var context = database.CreateContext();
        var user = await AccountSamples.CreateUserAsync(context, Ct);
        user.StartingLevel = start;
        await context.SaveChangesAsync(Ct);
        return user;
    }

    private static TestActor Actor(User user) => new(ActorType.User, user.Id);

    private PlacementService Placement(User user)
        => new(database.CreateContext(), Actor(user), new QuestionBuilder(), OptionsFactory.Create(new TestsOptions()), clock);

    private TestService Tests(User user)
        => new(
            database.CreateContext(),
            Actor(user),
            new QuestionBuilder(),
            new QuestionGrader(new AnswerChecker()),
            new FsrsScheduler(),
            Placement(user),
            OptionsFactory.Create(new TestsOptions()),
            OptionsFactory.Create(new LearningOptions()),
            clock);

    private LevelService Levels(User user)
        => new(
            database.CreateContext(),
            Actor(user),
            new QuestionBuilder(),
            Tests(user),
            Placement(user),
            OptionsFactory.Create(new TestsOptions()),
            OptionsFactory.Create(new LearningOptions()),
            clock);

    private async Task<StudySessionDto> SessionAsync(User user)
    {
        var service = new StudySessionService(
            database.CreateContext(),
            Actor(user),
            new FsrsScheduler(),
            new AnswerChecker(),
            new QuestionBuilder(),
            OptionsFactory.Create(new LearningOptions()),
            OptionsFactory.Create(new TestsOptions()),
            clock);
        var result = await service.GetAsync(null, Ct);
        result.Success.ShouldBeTrue(result.ErrorCode);
        return result.Data!;
    }
}
