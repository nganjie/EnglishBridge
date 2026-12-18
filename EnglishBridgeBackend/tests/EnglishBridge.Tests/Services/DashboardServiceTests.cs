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
using TestResult = EnglishBridge.Entities.Data.TestResult;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class DashboardServiceTests(TestDatabaseFixture database)
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider clock = new(Now);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Dashboard_ComputesPeriodsStreakWeekAndWords()
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var acquired = await ContentSamples.AddItemAsync(database, theme.Id, "aunt", Ct);
        var due = await ContentSamples.AddItemAsync(database, theme.Id, "uncle", Ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "cousin", Ct);
        var acquiredCard = await CardAsync(user, acquired, Skill.Recognize, stability: 8, due: Now.AddDays(8));
        await CardAsync(user, acquired, Skill.Listen, stability: 0.5, due: Now.AddDays(8));
        var dueCard = await CardAsync(user, due, Skill.Recognize, stability: 2, due: Now.AddDays(-1));
        await LogAsync(acquiredCard, Now.AddDays(-2), ReviewRating.Good, 3);
        await LogAsync(acquiredCard, Now.AddDays(-1), ReviewRating.Again, 1, durationMs: 120_000);
        await LogAsync(acquiredCard, Now, ReviewRating.Good, 8, durationMs: 5_000);
        await LogAsync(dueCard, Now.AddDays(-40), ReviewRating.Good, 2);
        await LogAsync(dueCard, Now.AddDays(-35), ReviewRating.Again, 2);
        await AttemptAsync(user, TestKind.ThemeEnd, Now.AddDays(-3), TimeSpan.FromMinutes(10), 80, theme.Id);
        await AttemptAsync(user, TestKind.SessionQuiz, Now, TimeSpan.FromMinutes(2), 60);
        await AttemptAsync(user, TestKind.SessionQuiz, Now.AddDays(-5), TimeSpan.FromMinutes(1), null);

        var dashboard = (await Service(user).GetDashboardAsync("UTC", Ct)).Data!;

        dashboard.CurrentStreak.ShouldBe(4);
        dashboard.RecordStreak.ShouldBe(4);
        dashboard.StudiedToday.ShouldBeTrue();
        dashboard.Current.ShouldBe(new PeriodStatsDto(3, 66, 1, 5 + 60 + 600 + 120));
        dashboard.Previous.ShouldBe(new PeriodStatsDto(2, 50, 1, 0));
        dashboard.QuizAverage.ShouldBe(60);
        dashboard.Week.Answers.ShouldBe(3);
        dashboard.Week.NewItems.ShouldBe(1);
        dashboard.Week.NewlyAcquired.ShouldBe(1);
        dashboard.Week.DaysStudied.ShouldBe(4);
        dashboard.Week.FocusItems.Select(i => i.ItemId).ShouldBe([acquired.Id]);

        dashboard.CardsPerDay.Count.ShouldBe(30);
        dashboard.CardsPerDay[^1].ShouldBe(new DayCountDto(new DateOnly(2026, 1, 15), 1));
        dashboard.CardsPerDay[^2].Count.ShouldBe(1);
        dashboard.CardsPerDay[^4].Count.ShouldBe(0);
        dashboard.Activity[0].Date.DayOfWeek.ShouldBe(DayOfWeek.Monday);
        dashboard.Activity[^1].ShouldBe(new DayCountDto(new DateOnly(2026, 1, 15), 2));
        dashboard.Activity.Count.ShouldBe((11 * 7) + 4);

        var visible = await VisibleItemCountAsync();
        dashboard.Words.ShouldBe(new WordCountsDto(0, 1, 0, 1, visible - 2));
        dashboard.Standing.Levels.Count.ShouldBe(6);
    }

    [Fact]
    public async Task Dashboard_CountsOnlyTheLearnerData_InTheirTimeZone()
    {
        var user = await LearnerAsync();
        var other = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "late", Ct);
        var mine = await CardAsync(user, item, Skill.Recognize, stability: 1, due: Now.AddDays(1));
        var theirs = await CardAsync(other, item, Skill.Recognize, stability: 1, due: Now.AddDays(1));
        await LogAsync(mine, new DateTimeOffset(2026, 1, 14, 23, 30, 0, TimeSpan.Zero), ReviewRating.Good, 1);
        await LogAsync(theirs, Now, ReviewRating.Good, 1);
        await LogAsync(theirs, Now.AddDays(-1), ReviewRating.Good, 1);

        var utc = (await Service(user).GetDashboardAsync(null, Ct)).Data!;
        var paris = (await Service(user).GetDashboardAsync("Europe/Paris", Ct)).Data!;

        utc.StudiedToday.ShouldBeFalse();
        utc.CurrentStreak.ShouldBe(1);
        utc.Current.CardsReviewed.ShouldBe(1);
        paris.StudiedToday.ShouldBeTrue();
        paris.CardsPerDay[^1].Count.ShouldBe(1);

        var summary = (await Service(user).GetSummaryAsync("Europe/Paris", Ct)).Data!;
        summary.ShouldBe(new ProgressSummaryDto(1, true, 0));
    }

    [Fact]
    public async Task Dashboard_ForANewLearner_IsEmptyAndStaysOnTheStartingLevel()
    {
        var user = await LearnerAsync(CefrLevel.B1);

        var dashboard = (await Service(user).GetDashboardAsync("UTC", Ct)).Data!;

        dashboard.CurrentStreak.ShouldBe(0);
        dashboard.RecordStreak.ShouldBe(0);
        dashboard.Current.ShouldBe(new PeriodStatsDto(0, null, 0, 0));
        dashboard.QuizAverage.ShouldBeNull();
        dashboard.Week.FocusItems.ShouldBeEmpty();
        dashboard.Standing.CurrentLevel.ShouldBe(CefrLevel.B1);
        dashboard.Words.New.ShouldBe(await VisibleItemCountAsync());
    }

    [Fact]
    public async Task Domains_ReportAcquiredShareAndValidatedLevels()
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var inactive = await ContentSamples.CreateThemeAsync(database, Ct, active: false);
        var first = await ContentSamples.AddItemAsync(database, theme.Id, "first", Ct);
        var second = await ContentSamples.AddItemAsync(database, theme.Id, "second", Ct);
        var upper = await ContentSamples.AddItemAsync(database, theme.Id, "upper", Ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "pending", Ct, ContentStatus.PendingReview);
        await SetLevelAsync(upper, CefrLevel.A2);
        await CardAsync(user, first, Skill.Recognize, stability: 10, due: Now.AddDays(5));
        await CardAsync(user, second, Skill.Recognize, stability: 40, due: Now.AddDays(5));
        await AttemptAsync(user, TestKind.ThemeEnd, Now.AddDays(-1), TimeSpan.FromMinutes(5), 90, theme.Id, passed: true);

        var domains = (await Service(user).GetDomainsAsync(Ct)).Data!;

        var domain = domains.Single(d => d.DomainId == theme.DomainId);
        domain.ShouldBe(domain with { ItemCount = 3, AcquiredCount = 2, Percent = 66, ValidatedThemes = 1 });
        var summary = domain.Themes.Single();
        summary.Levels.ShouldBe([CefrLevel.A1, CefrLevel.A2]);
        summary.ValidatedLevels.ShouldBe([CefrLevel.A1]);
        summary.NextLevel.ShouldBe(CefrLevel.A2);
        domains.ShouldNotContain(d => d.DomainId == inactive.DomainId);
    }

    [Fact]
    public async Task WeakItems_AreRankedByErrorsThenLapses_OverThirtyDays()
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var often = await ContentSamples.AddItemAsync(database, theme.Id, "often", Ct);
        var forgotten = await ContentSamples.AddItemAsync(database, theme.Id, "forgotten", Ct);
        var once = await ContentSamples.AddItemAsync(database, theme.Id, "once", Ct);
        var old = await ContentSamples.AddItemAsync(database, theme.Id, "old", Ct);
        var oftenCard = await CardAsync(user, often, Skill.Recognize, 1, Now);
        var forgottenCard = await CardAsync(user, forgotten, Skill.Produce, 1, Now, lapses: 3);
        var onceCard = await CardAsync(user, once, Skill.Recognize, 1, Now);
        var oldCard = await CardAsync(user, old, Skill.Recognize, 1, Now);
        foreach (var (card, days) in new[] { (oftenCard, 1), (oftenCard, 2), (forgottenCard, 3), (forgottenCard, 4), (onceCard, 1), (oldCard, 40) })
        {
            await LogAsync(card, Now.AddDays(-days), ReviewRating.Again, 1);
        }

        var weak = (await Service(user).GetWeakItemsAsync("UTC", Ct)).Data!;

        weak.Select(w => w.English).ShouldBe(["forgotten", "often", "once"]);
        weak[0].ShouldBe(new WeakItemDto(forgotten.Id, "forgotten", "traduction", theme.Id, theme.Name, CefrLevel.A1, 2, 3, MasteryState.Learning));
    }

    [Fact]
    public async Task TestHistory_ListsFinishedThemeTests_NewestFirst()
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var older = await AttemptAsync(user, TestKind.ThemeEnd, Now.AddDays(-3), TimeSpan.FromMinutes(5), 50, theme.Id);
        var newer = await AttemptAsync(user, TestKind.ThemeEnd, Now.AddDays(-1), TimeSpan.FromMinutes(5), 85, theme.Id, passed: true);
        await AttemptAsync(user, TestKind.ThemeEnd, Now, TimeSpan.Zero, null, theme.Id, completed: false);
        await AttemptAsync(user, TestKind.SessionQuiz, Now, TimeSpan.FromMinutes(1), 100);
        var tests = new TestService(
            database.CreateContext(),
            new TestActor(ActorType.User, user.Id),
            new QuestionBuilder(),
            new QuestionGrader(new AnswerChecker()),
            new FsrsScheduler(),
            new PlacementService(database.CreateContext(), new TestActor(ActorType.User, user.Id), new QuestionBuilder(), OptionsFactory.Create(new TestsOptions()), clock),
            OptionsFactory.Create(new TestsOptions()),
            OptionsFactory.Create(new LearningOptions()),
            clock);

        var page = (await tests.GetHistoryAsync(0, 20, Ct)).Data!;
        var second = (await tests.GetHistoryAsync(1, 1, Ct)).Data!;

        page.Meta.Total.ShouldBe(2);
        page.Data.Select(t => t.Id).ShouldBe([newer.Id, older.Id]);
        page.Data[0].ShouldBe(new TestHistoryEntryDto(newer.Id, theme.Id, theme.Name, CefrLevel.A1, Now.AddDays(-1), 85, true));
        second.Data.Single().Id.ShouldBe(older.Id);
    }

    private async Task<User> LearnerAsync(CefrLevel startingLevel = CefrLevel.A1)
    {
        await using var context = database.CreateContext();
        var user = await AccountSamples.CreateUserAsync(context, Ct);
        user.StartingLevel = startingLevel;
        await context.SaveChangesAsync(Ct);
        return user;
    }

    private async Task<int> VisibleItemCountAsync()
    {
        await using var context = database.CreateContext();
        return await context.Items.CountAsync(i => i.Status == ContentStatus.Validated && i.Theme!.IsActive && i.Theme.Domain!.IsActive, Ct);
    }

    private async Task SetLevelAsync(Item item, CefrLevel level)
    {
        await using var context = database.CreateContext(TestActor.Admin);
        await context.Items.Where(i => i.Id == item.Id).ExecuteUpdateAsync(s => s.SetProperty(i => i.Level, level), Ct);
    }

    private async Task<ReviewCard> CardAsync(User user, Item item, Skill skill, double stability, DateTimeOffset due, int lapses = 0)
    {
        await using var context = database.CreateContext();
        var card = new ReviewCard
        {
            UserId = user.Id,
            ItemId = item.Id,
            Skill = skill,
            State = CardState.Review,
            Stability = stability,
            Difficulty = 5,
            Due = due,
            Lapses = lapses,
            CreatedAt = Now.AddDays(-60),
        };
        context.ReviewCards.Add(card);
        await context.SaveChangesAsync(Ct);
        return card;
    }

    private async Task LogAsync(ReviewCard card, DateTimeOffset at, ReviewRating rating, double stability, int? durationMs = null)
    {
        await using var context = database.CreateContext();
        context.ReviewLogs.Add(new ReviewLog
        {
            CardId = card.Id,
            Rating = rating,
            ReviewedAt = at,
            DurationMs = durationMs,
            StateBefore = CardState.Review,
            StabilityAfter = stability,
            DifficultyAfter = 5,
            DueAfter = at.AddDays(1),
        });
        await context.SaveChangesAsync(Ct);
    }

    private async Task<TestResult> AttemptAsync(
        User user,
        TestKind kind,
        DateTimeOffset completedAt,
        TimeSpan length,
        int? score,
        Guid? themeId = null,
        bool passed = false,
        bool completed = true)
    {
        await using var context = database.CreateContext();
        var attempt = new TestResult
        {
            UserId = user.Id,
            Kind = kind,
            ThemeId = themeId,
            Level = themeId is null ? null : CefrLevel.A1,
            Score = score,
            Passed = passed,
            StartedAt = completedAt - length,
            CompletedAt = completed ? completedAt : null,
        };
        context.TestResults.Add(attempt);
        await context.SaveChangesAsync(Ct);
        return attempt;
    }

    private DashboardService Service(User user)
        => new(
            database.CreateContext(),
            new TestActor(ActorType.User, user.Id),
            OptionsFactory.Create(new LearningOptions()),
            OptionsFactory.Create(new TestsOptions()),
            clock);
}
