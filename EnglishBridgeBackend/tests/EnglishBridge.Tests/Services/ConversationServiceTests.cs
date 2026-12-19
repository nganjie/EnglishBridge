using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Conversations;
using EnglishBridge.Models.Mistakes;
using EnglishBridge.Models.Study;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class ConversationServiceTests(TestDatabaseFixture database)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider clock = new(Now);
    private readonly FakePartner partner = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Options_ListsAllScenarios_WithTheWorkingLevel()
    {
        var user = await LearnerAsync();

        var options = (await Service(user).OptionsAsync(Ct)).Data!;

        options.Available.ShouldBeTrue();
        options.RemainingToday.ShouldBe(3);
        options.MaxTurns.ShouldBe(ConversationService.MaxTurns);
        options.Scenarios.Count.ShouldBe(24);
        options.Level.ShouldBe(CefrLevel.A1);
        (await Service(user, configured: false).OptionsAsync(Ct)).Data!.Available.ShouldBeFalse();
    }

    [Fact]
    public async Task Start_OpensWithTheScenarioLine_WithoutCallingTheAi()
    {
        var user = await LearnerAsync();

        var conversation = (await Service(user).StartAsync(new StartConversationRequest("b1-2"), Ct)).Data!;

        conversation.Scenario.Id.ShouldBe("b1-2");
        conversation.Level.ShouldBe(CefrLevel.B1);
        conversation.Messages.ShouldHaveSingleItem().Speaker.ShouldBe(ConversationSpeaker.Assistant);
        conversation.Messages[0].Text.ShouldBe(ConversationScenarios.Find("b1-2")!.Opening);
        partner.Calls.ShouldBe(0);
        (await Service(user).StartAsync(new StartConversationRequest("zz"), Ct)).ErrorCode.ShouldBe(ConversationErrorCodes.InvalidRequest);
        (await Service(user, configured: false).StartAsync(new StartConversationRequest("a1-1"), Ct)).ErrorCode.ShouldBe(ConversationErrorCodes.Unavailable);
    }

    [Fact]
    public async Task Send_StoresTheCorrectedTurn_AndSendsMatchingItemsBackToRevision()
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var english = ContentSamples.UniqueName("agree");
        var item = await ContentSamples.AddItemAsync(database, theme.Id, english, Ct);
        var produce = await AddProduceCardAsync(user, item);
        var started = (await Service(user).StartAsync(new StartConversationRequest("a1-1"), Ct)).Data!;
        partner.Next = new PartnerReply("Nice to meet you!", [new ConversationCorrection("I am agree", english, "Verbe.")]);

        var result = (await Service(user).SendAsync(started.Id, new SendMessageRequest("  I am agree, my name is Léa  "), Ct)).Data!;

        result.Messages.Count.ShouldBe(3);
        result.Messages[1].Speaker.ShouldBe(ConversationSpeaker.Learner);
        result.Messages[1].Text.ShouldBe("I am agree, my name is Léa");
        result.Messages[1].Corrections.ShouldHaveSingleItem().Original.ShouldBe("I am agree");
        result.Messages[2].Text.ShouldBe("Nice to meet you!");
        result.LearnerTurns.ShouldBe(1);
        result.RemainingToday.ShouldBe(2);
        partner.LastMessages!.Count.ShouldBe(2);
        partner.LastClosing.ShouldBeFalse();
        (await LogsAsync(produce.Id)).ShouldHaveSingleItem().Origin.ShouldBe(ReviewOrigin.Chat);
        var trap = (await new MistakeService(database.CreateContext(), new TestActor(ActorType.User, user.Id)).ListAsync(Ct)).Data!.Mistakes.ShouldHaveSingleItem();
        trap.Source.ShouldBe(MistakeSource.Conversation);
        trap.Category.ShouldBeNull();

        var reopened = (await Service(user).GetAsync(started.Id, Ct)).Data!;
        reopened.Messages[1].Corrections.ShouldHaveSingleItem().Correction.ShouldBe(english);
        var history = (await Service(user).HistoryAsync(Ct)).Data!.ShouldHaveSingleItem();
        history.Title.ShouldBe("Se présenter");
        history.CorrectionCount.ShouldBe(1);
        (await Service(await LearnerAsync()).GetAsync(started.Id, Ct)).ErrorCode.ShouldBe(ConversationErrorCodes.NotFound);
    }

    [Fact]
    public async Task Send_EnforcesTheRules()
    {
        var user = await LearnerAsync();
        var service = Service(user);
        var id = (await service.StartAsync(new StartConversationRequest("a1-2"), Ct)).Data!.Id;

        (await service.SendAsync(id, new SendMessageRequest(" "), Ct)).ErrorCode.ShouldBe(ConversationErrorCodes.InvalidRequest);
        (await service.SendAsync(id, new SendMessageRequest(new string('a', 501)), Ct)).ErrorCode.ShouldBe(ConversationErrorCodes.InvalidRequest);
        (await service.SendAsync(Guid.NewGuid(), new SendMessageRequest("Hi"), Ct)).ErrorCode.ShouldBe(ConversationErrorCodes.NotFound);
        partner.Next = null;
        (await service.SendAsync(id, new SendMessageRequest("A coffee please"), Ct)).ErrorCode.ShouldBe(ConversationErrorCodes.ReplyFailed);
        (await Service(user).GetAsync(id, Ct)).Data!.Messages.Count.ShouldBe(1);

        partner.Next = new PartnerReply("Sure.", []);
        for (var i = 0; i < 3; i++)
        {
            (await Service(user).SendAsync(id, new SendMessageRequest("A coffee please"), Ct)).Success.ShouldBeTrue();
        }

        (await Service(user).SendAsync(id, new SendMessageRequest("And a cake"), Ct)).ErrorCode.ShouldBe(ConversationErrorCodes.DailyLimit);
        clock.Advance(TimeSpan.FromDays(1));
        (await Service(user).OptionsAsync(Ct)).Data!.RemainingToday.ShouldBe(3);

        var ended = (await Service(user).EndAsync(id, Ct)).Data!;
        ended.Ended.ShouldBeTrue();
        (await Service(user).SendAsync(id, new SendMessageRequest("Bye"), Ct)).ErrorCode.ShouldBe(ConversationErrorCodes.Ended);
    }

    [Fact]
    public async Task Send_TheLastTurn_ClosesTheConversation()
    {
        var user = await LearnerAsync();
        var id = (await Service(user, daily: 100).StartAsync(new StartConversationRequest("a1-3"), Ct)).Data!.Id;
        partner.Next = new PartnerReply("I see.", []);

        ConversationDto? last = null;
        for (var i = 0; i < ConversationService.MaxTurns; i++)
        {
            last = (await Service(user, daily: 100).SendAsync(id, new SendMessageRequest("Yes"), Ct)).Data!;
        }

        partner.LastClosing.ShouldBeTrue();
        last!.Ended.ShouldBeTrue();
        last.LearnerTurns.ShouldBe(ConversationService.MaxTurns);
    }

    private async Task<User> LearnerAsync()
    {
        await using var context = database.CreateContext();
        return await AccountSamples.CreateUserAsync(context, Ct);
    }

    private async Task<ReviewCard> AddProduceCardAsync(User user, Item item)
    {
        await using var context = database.CreateContext();
        var card = new ReviewCard
        {
            UserId = user.Id,
            ItemId = item.Id,
            Skill = Skill.Produce,
            State = CardState.Review,
            Stability = 10,
            Difficulty = 5,
            Due = Now.AddDays(5),
            LastReview = Now.AddDays(-5),
            Reps = 3,
            CreatedAt = Now.AddDays(-30),
        };
        context.ReviewCards.Add(card);
        await context.SaveChangesAsync(Ct);
        return card;
    }

    private async Task<List<ReviewLog>> LogsAsync(Guid cardId)
    {
        await using var context = database.CreateContext();
        return await context.ReviewLogs.AsNoTracking().Where(l => l.CardId == cardId).ToListAsync(Ct);
    }

    private ConversationService Service(User user, bool configured = true, int daily = 3)
        => new(
            database.CreateContext(),
            new TestActor(ActorType.User, user.Id),
            partner,
            new FsrsScheduler(),
            OptionsFactory.Create(new ClaudeOptions { ApiKey = configured ? "test-key" : null, DailyConversationMessages = daily }),
            TestSettings.Create(database, claude: new ClaudeOptions { DailyConversationMessages = daily }),
            clock);

    private sealed class FakePartner : IConversationPartner
    {
        public PartnerReply? Next { get; set; } = new("Hello!", []);

        public int Calls { get; private set; }

        public List<ConversationMessage>? LastMessages { get; private set; }

        public bool LastClosing { get; private set; }

        public Task<PartnerReply?> ReplyAsync(ConversationScenario scenario, CefrLevel level, IReadOnlyList<ConversationMessage> messages, bool closing, CancellationToken ct)
        {
            Calls++;
            LastMessages = messages.ToList();
            LastClosing = closing;
            return Task.FromResult(Next);
        }
    }
}
