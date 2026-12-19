using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Mistakes;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Writing;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class WritingServiceTests(TestDatabaseFixture database)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private const string Text = "Yesterday I goed to the park with my friends and we play football all the afternoon.";
    private readonly FakeTimeProvider clock = new(Now);
    private readonly FakeCorrector corrector = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Dictation_UsesExamplesOfSeenItemsOnly()
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var seen = await ContentSamples.AddItemAsync(database, theme.Id, ContentSamples.UniqueName("seen"), Ct);
        await ContentSamples.AddItemAsync(database, theme.Id, ContentSamples.UniqueName("unseen"), Ct);
        await AddCardAsync(user, seen, Skill.Listen);

        var sentences = (await Service(user).DictationAsync(Ct)).Data!.Sentences;

        sentences.ShouldHaveSingleItem().ItemId.ShouldBe(seen.Id);
        sentences[0].Text.ShouldBe(seen.Examples[0].English);
    }

    [Fact]
    public async Task CheckDictation_Wrong_SendsTheListenCardBack()
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, ContentSamples.UniqueName("word"), Ct);
        var listen = await AddCardAsync(user, item, Skill.Listen);

        var right = (await Service(user).CheckDictationAsync(new CheckDictationRequest(item.Id, 0, item.Examples[0].English.ToUpperInvariant()), Ct)).Data!;
        right.Correct.ShouldBeTrue();
        (await LogsAsync(listen.Id)).ShouldBeEmpty();

        var wrong = (await Service(user).CheckDictationAsync(new CheckDictationRequest(item.Id, 0, "Example"), Ct)).Data!;
        wrong.Correct.ShouldBeFalse();
        wrong.Translation.ShouldBe("Exemple.");
        wrong.Expected.ShouldContain(w => w.Status == DictationWordStatus.Missing);
        var log = (await LogsAsync(listen.Id)).ShouldHaveSingleItem();
        log.Rating.ShouldBe(ReviewRating.Again);
        log.Origin.ShouldBe(ReviewOrigin.Writing);

        (await Service(user).CheckDictationAsync(new CheckDictationRequest(item.Id, 3, "x"), Ct)).ErrorCode.ShouldBe(WritingErrorCodes.NotFound);
    }

    [Fact]
    public async Task Options_GivesThePromptsOfTheLevel_AndAvailability()
    {
        var user = await LearnerAsync();

        var options = (await Service(user).OptionsAsync(Ct)).Data!;

        options.Available.ShouldBeTrue();
        options.RemainingToday.ShouldBe(2);
        options.Prompts.Count.ShouldBe(5);
        options.Prompts.ShouldAllBe(p => p.Level == options.Level);
        (await Service(user, configured: false).OptionsAsync(Ct)).Data!.Available.ShouldBeFalse();
    }

    [Fact]
    public async Task Submit_SavesTheCorrection_AndSendsMatchingItemsBackToRevision()
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var english = ContentSamples.UniqueName("went");
        var item = await ContentSamples.AddItemAsync(database, theme.Id, english, Ct);
        var produce = await AddCardAsync(user, item, Skill.Produce);
        var recognize = await AddCardAsync(user, item, Skill.Recognize);
        corrector.Next = Correction(new WritingMistake("goed", english.ToUpperInvariant(), MistakeCategory.Grammar, "Verbe irrégulier."));

        var result = (await Service(user).SubmitAsync(new SubmitWritingRequest("a2-1", null, Text), Ct)).Data!;

        result.Topic.ShouldBe("Ton dernier week-end");
        result.RemainingToday.ShouldBe(1);
        result.Correction.Mistakes.ShouldHaveSingleItem();
        corrector.LastTopic.ShouldStartWith("Ton dernier week-end — ");
        (await LogsAsync(produce.Id)).ShouldHaveSingleItem().Origin.ShouldBe(ReviewOrigin.Writing);
        (await LogsAsync(recognize.Id)).ShouldBeEmpty();

        var history = (await Service(user).HistoryAsync(Ct)).Data!;
        history.ShouldHaveSingleItem().MistakeCount.ShouldBe(1);
        var reopened = (await Service(user).GetAsync(history[0].Id, Ct)).Data!;
        reopened.Text.ShouldBe(Text);
        reopened.Correction.Corrected.ShouldBe(result.Correction.Corrected);
        reopened.Correction.Mistakes.ShouldBe(result.Correction.Mistakes);
        reopened.Correction.EstimatedLevel.ShouldBe(CefrLevel.A2);
        (await Service(await LearnerAsync()).GetAsync(history[0].Id, Ct)).ErrorCode.ShouldBe(WritingErrorCodes.NotFound);
    }

    [Fact]
    public async Task Submit_EnforcesTheRules()
    {
        var user = await LearnerAsync();
        var service = Service(user);

        (await service.SubmitAsync(new SubmitWritingRequest(null, null, Text), Ct)).ErrorCode.ShouldBe(WritingErrorCodes.InvalidRequest);
        (await service.SubmitAsync(new SubmitWritingRequest("zz", null, Text), Ct)).ErrorCode.ShouldBe(WritingErrorCodes.InvalidRequest);
        (await service.SubmitAsync(new SubmitWritingRequest(null, "Free topic", "Too short."), Ct)).ErrorCode.ShouldBe(WritingErrorCodes.InvalidRequest);
        (await Service(user, configured: false).SubmitAsync(new SubmitWritingRequest(null, "Free topic", Text), Ct)).ErrorCode.ShouldBe(WritingErrorCodes.Unavailable);

        corrector.Next = null;
        (await service.SubmitAsync(new SubmitWritingRequest(null, "Free topic", Text), Ct)).ErrorCode.ShouldBe(WritingErrorCodes.CorrectionFailed);

        corrector.Next = Correction();
        (await service.SubmitAsync(new SubmitWritingRequest(null, "Free topic", Text), Ct)).Success.ShouldBeTrue();
        (await service.SubmitAsync(new SubmitWritingRequest(null, "Free topic", Text), Ct)).Success.ShouldBeTrue();
        (await service.SubmitAsync(new SubmitWritingRequest(null, "Free topic", Text), Ct)).ErrorCode.ShouldBe(WritingErrorCodes.DailyLimit);

        clock.Advance(TimeSpan.FromDays(1));
        (await Service(user).OptionsAsync(Ct)).Data!.RemainingToday.ShouldBe(2);
    }

    [Fact]
    public async Task Submit_AddsTheMistakesToTheLearnersTraps_CountingRepeats()
    {
        var user = await LearnerAsync();
        var agree = new WritingMistake("I am agree", "I agree", MistakeCategory.Grammar, "« agree » est un verbe.");
        corrector.Next = Correction(agree, agree with { Original = "i am  AGREE" }, new WritingMistake("same", "same", MistakeCategory.Style, "Rien."));
        await Service(user).SubmitAsync(new SubmitWritingRequest("a2-1", null, Text), Ct);
        corrector.Next = Correction(agree with { Explanation = "On dit « I agree »." });
        await Service(user).SubmitAsync(new SubmitWritingRequest("a2-1", null, Text), Ct);

        var traps = (await new MistakeService(database.CreateContext(), new TestActor(ActorType.User, user.Id)).ListAsync(Ct)).Data!;

        traps.Total.ShouldBe(1);
        var trap = traps.Mistakes.ShouldHaveSingleItem();
        trap.Original.ShouldBe("I am agree");
        trap.Correction.ShouldBe("I agree");
        trap.Occurrences.ShouldBe(2);
        trap.Explanation.ShouldBe("On dit « I agree ».");
        trap.Category.ShouldBe(MistakeCategory.Grammar);
        trap.Source.ShouldBe(MistakeSource.Writing);
    }

    private static WritingCorrection Correction(params WritingMistake[] mistakes)
        => new("Yesterday I went to the park.", "Yesterday I went to the park with my friends.", mistakes, "Bon travail.", CefrLevel.A2);

    private async Task<User> LearnerAsync()
    {
        await using var context = database.CreateContext();
        return await AccountSamples.CreateUserAsync(context, Ct);
    }

    private async Task<ReviewCard> AddCardAsync(User user, Item item, Skill skill)
    {
        await using var context = database.CreateContext();
        var card = new ReviewCard
        {
            UserId = user.Id,
            ItemId = item.Id,
            Skill = skill,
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

    private WritingService Service(User user, bool configured = true)
        => new(
            database.CreateContext(),
            new TestActor(ActorType.User, user.Id),
            corrector,
            new FsrsScheduler(),
            OptionsFactory.Create(new ClaudeOptions { ApiKey = configured ? "test-key" : null, DailyCorrections = 2 }),
            TestSettings.Create(database, claude: new ClaudeOptions { DailyCorrections = 2 }),
            clock);

    private sealed class FakeCorrector : IWritingCorrector
    {
        public WritingCorrection? Next { get; set; } = Correction();

        public string? LastTopic { get; private set; }

        public Task<WritingCorrection?> CorrectAsync(string topic, string text, CefrLevel level, CancellationToken ct)
        {
            LastTopic = topic;
            return Task.FromResult(Next);
        }
    }
}
