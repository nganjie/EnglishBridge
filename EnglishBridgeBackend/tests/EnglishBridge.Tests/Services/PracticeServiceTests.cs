using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace EnglishBridge.Tests.Services;

/// <summary>Révision à la demande : un thème, un niveau ou les erreurs récentes (spec revision-a-la-demande).</summary>
[Collection(DatabaseTestGroup.Name)]
public sealed class PracticeServiceTests(TestDatabaseFixture database)
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 3, 10, 10, 0, 0, TimeSpan.Zero));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Options_ListStartedThemesAndLevels_AndRecentMistakes()
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var a1 = await AddItemAsync(theme.Id, "apple", CefrLevel.A1);
        var b1 = await AddItemAsync(theme.Id, "appeal", CefrLevel.B1);
        await AddItemAsync(theme.Id, "unseen", CefrLevel.A2);
        var recent = await CardAsync(user, a1, Skill.Recognize, 2);
        await CardAsync(user, a1, Skill.Produce, 2);
        var old = await CardAsync(user, b1, Skill.Recognize, 2);
        var corrected = await CardAsync(user, b1, Skill.Produce, 2);
        await LogAsync(recent, ReviewRating.Again, days: 3);
        await LogAsync(old, ReviewRating.Again, days: 20);
        await LogAsync(corrected, ReviewRating.Again, days: 5);
        await LogAsync(corrected, ReviewRating.Good, days: 4);

        var options = (await Service(user).GetOptionsAsync(Ct)).Data!;

        options.Themes.Select(t => (t.ThemeId, t.Level, t.Items)).ShouldBe([(theme.Id, CefrLevel.A1, 1), (theme.Id, CefrLevel.B1, 1)]);
        options.Themes[0].ThemeName.ShouldBe(theme.Name);
        options.Levels.ShouldBe([new PracticeLevelDto(CefrLevel.A1, 1), new PracticeLevelDto(CefrLevel.B1, 1)]);
        options.Mistakes.ShouldBe(1);
    }

    [Fact]
    public async Task ThemeSession_TakesAtMost20SeenCards_MostFragileFirst()
    {
        var user = await LearnerAsync();
        var other = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        for (var i = 0; i < 25; i++)
        {
            var item = await AddItemAsync(theme.Id, $"word {i:00}", CefrLevel.A1);
            await CardAsync(user, item, Skill.Recognize, stability: 1 + i);
        }

        var otherLevel = await AddItemAsync(theme.Id, "later", CefrLevel.A2);
        await CardAsync(user, otherLevel, Skill.Recognize, stability: 0.1);
        var fresh = await AddItemAsync(theme.Id, "fresh", CefrLevel.A1);
        await CardAsync(user, fresh, Skill.Listen, stability: null);
        var strangers = await AddItemAsync(theme.Id, "theirs", CefrLevel.A1);
        await CardAsync(other, strangers, Skill.Recognize, stability: 0.1);
        await AddItemAsync(theme.Id, "never seen", CefrLevel.A1);

        var session = (await Service(user).StartAsync(new StartPracticeRequest(PracticeScope.Theme, theme.Id, CefrLevel.A1), Ct)).Data!;

        session.Cards.Count.ShouldBe(20);
        session.Cards[0].Item.English.ShouldBe("fresh");
        session.Cards[0].Card.Skill.ShouldBe(Skill.Listen);
        session.Cards.Skip(1).Select(c => c.Item.English).ShouldBe(Enumerable.Range(0, 19).Select(i => $"word {i:00}"));
        session.Cards[1].Card.Intervals.Count.ShouldBe(4);
    }

    [Fact]
    public async Task LevelSession_CoversEveryTheme_AndMistakesSession_ShowsNewestErrorFirst()
    {
        var user = await LearnerAsync();
        var first = await ContentSamples.CreateThemeAsync(database, Ct);
        var second = await ContentSamples.CreateThemeAsync(database, Ct);
        var one = await CardAsync(user, await AddItemAsync(first.Id, "one", CefrLevel.C1), Skill.Recognize, 5);
        var two = await CardAsync(user, await AddItemAsync(second.Id, "two", CefrLevel.C1), Skill.Produce, 3);
        await CardAsync(user, await AddItemAsync(second.Id, "three", CefrLevel.C2), Skill.Produce, 1);
        await LogAsync(one, ReviewRating.Again, days: 1);
        await LogAsync(two, ReviewRating.Again, days: 2);

        var level = (await Service(user).StartAsync(new StartPracticeRequest(PracticeScope.Level, null, CefrLevel.C1), Ct)).Data!;
        level.Cards.Select(c => c.Item.English).ShouldBe(["two", "one"]);

        var mistakes = (await Service(user).StartAsync(new StartPracticeRequest(PracticeScope.Mistakes, null, null), Ct)).Data!;
        mistakes.Cards.Select(c => c.Item.English).ShouldBe(["one", "two"]);
    }

    [Fact]
    public async Task Answer_GoesThroughFsrsEarly_OutsideTheDailyQuota()
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var card = await CardAsync(user, await AddItemAsync(theme.Id, "early", CefrLevel.A1), Skill.Recognize, 10, due: clock.GetUtcNow().AddDays(9));

        var answer = (await Service(user).AnswerAsync(card.Id, new AnswerCardRequest(ReviewRating.Again, card.Reps, 1500), Ct)).Data!;

        answer.State.ShouldBe(CardState.Relearning);
        answer.Due.ShouldBeLessThan(clock.GetUtcNow().AddDays(1));
        await using var context = database.CreateContext();
        var log = await context.ReviewLogs.SingleAsync(l => l.CardId == card.Id, Ct);
        log.Origin.ShouldBe(ReviewOrigin.Practice);
        log.DurationMs.ShouldBe(1500);

        // La session du jour ne compte pas cette réponse.
        var session = (await StudyService(user).GetAsync(null, Ct)).Data!;
        session.Counts.Reviewed.ShouldBe(0);
    }

    [Fact]
    public async Task Answer_RefusesStaleReps_OtherLearnersCard_AndBadRequests()
    {
        var user = await LearnerAsync();
        var stranger = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var card = await CardAsync(user, await AddItemAsync(theme.Id, "twice", CefrLevel.A1), Skill.Recognize, 10);

        (await Service(user).AnswerAsync(card.Id, new AnswerCardRequest(ReviewRating.Good, card.Reps), Ct)).Success.ShouldBeTrue();
        (await Service(user).AnswerAsync(card.Id, new AnswerCardRequest(ReviewRating.Good, card.Reps), Ct)).ErrorCode.ShouldBe(StudyErrorCodes.CardNotDue);
        (await Service(stranger).AnswerAsync(card.Id, new AnswerCardRequest(ReviewRating.Good, card.Reps + 1), Ct)).ErrorCode.ShouldBe(StudyErrorCodes.CardNotFound);
        (await Service(user).AnswerAsync(card.Id, new AnswerCardRequest(null, card.Reps + 1), Ct)).ErrorCode.ShouldBe(StudyErrorCodes.InvalidRequest);
        (await Service(user).StartAsync(new StartPracticeRequest(PracticeScope.Theme, null, CefrLevel.A1), Ct)).ErrorCode.ShouldBe(StudyErrorCodes.InvalidRequest);
        (await Service(user).StartAsync(new StartPracticeRequest(PracticeScope.Level, null, null), Ct)).ErrorCode.ShouldBe(StudyErrorCodes.InvalidRequest);
        (await Service(user).StartAsync(new StartPracticeRequest(null, null, null), Ct)).ErrorCode.ShouldBe(StudyErrorCodes.InvalidRequest);
    }

    private async Task<User> LearnerAsync()
    {
        await using var context = database.CreateContext();
        return await AccountSamples.CreateUserAsync(context, Ct);
    }

    private async Task<Item> AddItemAsync(Guid themeId, string english, CefrLevel level)
    {
        await using var context = database.CreateContext(TestActor.Admin);
        var item = ContentSamples.NewItem(themeId, english);
        item.Level = level;
        context.Items.Add(item);
        await context.SaveChangesAsync(Ct);
        return item;
    }

    private async Task<ReviewCard> CardAsync(User user, Item item, Skill skill, double? stability, DateTimeOffset? due = null)
    {
        await using var context = database.CreateContext();
        var card = new ReviewCard
        {
            UserId = user.Id,
            ItemId = item.Id,
            Skill = skill,
            State = stability is null ? CardState.Learning : CardState.Review,
            Step = stability is null ? 0 : null,
            Stability = stability,
            Difficulty = stability is null ? null : 5,
            Due = due ?? clock.GetUtcNow().AddDays(5),
            LastReview = stability is null ? null : clock.GetUtcNow().AddDays(-5),
            Reps = stability is null ? 0 : 3,
            CreatedAt = clock.GetUtcNow().AddDays(-30),
        };
        context.ReviewCards.Add(card);
        await context.SaveChangesAsync(Ct);
        return card;
    }

    private async Task LogAsync(ReviewCard card, ReviewRating rating, int days)
    {
        await using var context = database.CreateContext();
        context.ReviewLogs.Add(new ReviewLog
        {
            CardId = card.Id,
            Rating = rating,
            ReviewedAt = clock.GetUtcNow().AddDays(-days),
            StateBefore = CardState.Review,
            StabilityAfter = 1,
            DifficultyAfter = 5,
            DueAfter = clock.GetUtcNow(),
        });
        await context.SaveChangesAsync(Ct);
    }

    private PracticeService Service(User user)
        => new(database.CreateContext(), new TestActor(ActorType.User, user.Id), new FsrsScheduler(), Microsoft.Extensions.Options.Options.Create(new LearningOptions()), clock);

    private StudySessionService StudyService(User user)
        => new(
            database.CreateContext(),
            new TestActor(ActorType.User, user.Id),
            new FsrsScheduler(),
            new AnswerChecker(),
            new QuestionBuilder(),
            Microsoft.Extensions.Options.Options.Create(new LearningOptions()),
            Microsoft.Extensions.Options.Options.Create(new EnglishBridge.Api.Extensions.TestsOptions()),
            clock);
}
