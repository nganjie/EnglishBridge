using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Challenges;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Conversations;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Tests;
using EnglishBridge.Models.Writing;
using EnglishBridge.Tests.Fixtures;
using Microsoft.Extensions.Time.Testing;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class ChallengeServiceTests(TestDatabaseFixture database)
{
    // Samedi 19 décembre 2026 : la semaine va du lundi 14 au dimanche 20.
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Monday = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider clock = new(Now);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NewLearner_HasThreeChallengesAtTheLevel_WithNothingDone()
    {
        var user = await LearnerAsync();

        var week = (await Service(user).GetAsync(null, Ct)).Data!;

        week.WeekStart.ShouldBe(new DateOnly(2026, 12, 14));
        week.WeekEnd.ShouldBe(new DateOnly(2026, 12, 20));
        week.DaysLeft.ShouldBe(2);
        week.Challenges.Select(c => c.Kind).ShouldBe([ChallengeKind.Conversation, ChallengeKind.Writing, ChallengeKind.Regularity]);
        week.Challenges.ShouldAllBe(c => c.Level == CefrLevel.A1 && c.Progress == 0 && !c.Completed && c.Available);
        week.LastWeekCompleted.ShouldBe(0);
        (await Service(user, configured: false).GetAsync(null, Ct)).Data!.Challenges[0].Available.ShouldBeFalse();
    }

    [Fact]
    public async Task Progress_ComesFromTheWeeksActivity()
    {
        var user = await LearnerAsync();
        var plan = WeeklyChallenges.Plan(CefrLevel.A1, new DateOnly(2026, 12, 14));
        await using (var context = database.CreateContext())
        {
            // Oral : 6 répliques cette semaine dans la situation du défi ; une autre situation ne compte pas.
            context.Conversations.Add(Conversation(user, plan.Scenario.Id, 6, Monday));
            context.Conversations.Add(Conversation(user, "a1-4" == plan.Scenario.Id ? "a1-3" : "a1-4", 9, Monday.AddDays(1)));
            // Écrit : sur le sujet du défi, assez long ; une rédaction de la semaine passée ne compte pas.
            context.Writings.Add(Writing(user, plan.Prompt.Id, plan.Prompt.MinWords + 3, Monday.AddDays(2)));
            context.Writings.Add(Writing(user, plan.Prompt.Id, 200, Monday.AddDays(-3)));
            // Régularité : un test jeudi, et vendredi une révision.
            context.TestResults.Add(new EnglishBridge.Entities.Data.TestResult { UserId = user.Id, Kind = TestKind.ThemeEnd, StartedAt = Monday.AddDays(3), CompletedAt = Monday.AddDays(3), Score = 90, Passed = true });
            await context.SaveChangesAsync(Ct);
        }

        await AddReviewAsync(user, Monday.AddDays(4));

        var challenges = (await Service(user).GetAsync(null, Ct)).Data!.Challenges;

        challenges[0].Progress.ShouldBe(6);
        challenges[0].Completed.ShouldBeTrue();
        challenges[1].Completed.ShouldBeTrue();
        challenges[2].Progress.ShouldBe(5);
        challenges[2].Completed.ShouldBeTrue();
    }

    [Fact]
    public async Task LastWeek_CountsTheChallengesCompletedThen()
    {
        var user = await LearnerAsync();
        var lastMonday = new DateOnly(2026, 12, 7);
        var plan = WeeklyChallenges.Plan(CefrLevel.A1, lastMonday);
        await using (var context = database.CreateContext())
        {
            context.Writings.Add(Writing(user, plan.Prompt.Id, plan.Prompt.MinWords, Monday.AddDays(-6)));
            await context.SaveChangesAsync(Ct);
        }

        var week = (await Service(user).GetAsync(null, Ct)).Data!;

        week.LastWeekCompleted.ShouldBe(1);
        week.Challenges[2].Progress.ShouldBe(0);
    }

    private static Conversation Conversation(User user, string scenarioId, int turns, DateTimeOffset at)
    {
        var messages = new List<ConversationMessage> { new(ConversationSpeaker.Assistant, "Hi!", [], at) };
        for (var i = 0; i < turns; i++)
        {
            messages.Add(new ConversationMessage(ConversationSpeaker.Learner, "Hello", [], at.AddMinutes(i)));
            messages.Add(new ConversationMessage(ConversationSpeaker.Assistant, "Yes?", [], at.AddMinutes(i)));
        }

        return new Conversation
        {
            UserId = user.Id,
            ScenarioId = scenarioId,
            Level = CefrLevel.A1,
            StartedAt = at,
            UpdatedAt = at.AddMinutes(turns),
            LearnerTurns = turns,
            Messages = messages,
        };
    }

    private static Writing Writing(User user, string promptId, int words, DateTimeOffset at) => new()
    {
        UserId = user.Id,
        PromptId = promptId,
        Topic = "Sujet",
        Text = string.Join(' ', Enumerable.Repeat("word", words)),
        WordCount = words,
        Correction = new WritingCorrection("ok", "ok", [], "Bien.", CefrLevel.A1),
        CreatedAt = at,
    };

    private async Task AddReviewAsync(User user, DateTimeOffset at)
    {
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, ContentSamples.UniqueName("word"), Ct);
        await using var context = database.CreateContext();
        var card = new ReviewCard { UserId = user.Id, ItemId = item.Id, Skill = Skill.Recognize, State = CardState.Review, Due = at.AddDays(3), CreatedAt = at };
        context.ReviewCards.Add(card);
        context.ReviewLogs.Add(new ReviewLog { CardId = card.Id, Rating = ReviewRating.Good, ReviewedAt = at, StateBefore = CardState.Learning, StabilityAfter = 3, DifficultyAfter = 5, DueAfter = at.AddDays(3) });
        await context.SaveChangesAsync(Ct);
    }

    private async Task<User> LearnerAsync()
    {
        await using var context = database.CreateContext();
        return await AccountSamples.CreateUserAsync(context, Ct);
    }

    private ChallengeService Service(User user, bool configured = true)
        => new(
            database.CreateContext(),
            new TestActor(ActorType.User, user.Id),
            OptionsFactory.Create(new ClaudeOptions { ApiKey = configured ? "test-key" : null }),
            clock);
}
