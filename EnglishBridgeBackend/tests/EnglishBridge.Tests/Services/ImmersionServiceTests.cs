using EnglishBridge.Api.Services;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Immersion;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class ImmersionServiceTests(TestDatabaseFixture database)
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 19, 10, 0, 0, TimeSpan.Zero));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string UniqueWord(string prefix) => $"{prefix}{Guid.NewGuid():N}"[..20];

    [Fact]
    public async Task Create_ByTheAi_WaitsForReview_AndIsHiddenFromLearnersUntilValidated()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);

        var created = await Service(TestActor.Ai).CreateAsync(Video(theme.Id, ContentSamples.UniqueName("Six Minute English")), Ct);

        created.Success.ShouldBeTrue();
        created.Data!.Status.ShouldBe(ContentStatus.PendingReview);
        created.Data.Source.ShouldBe(ContentSource.Ai);
        var learner = await LearnerAsync();
        (await Service(learner).ListVisibleAsync(null, theme.Id, Ct)).Data!.ShouldBeEmpty();
        (await Service(learner).GetVisibleAsync(created.Data.Id, Ct)).ErrorCode.ShouldBe(ImmersionErrorCodes.NotFound);

        await using (var context = database.CreateContext(TestActor.Admin))
        {
            var report = await new ReviewService(context).ValidateAsync(
                new ReviewSelection(null, null, null, [new ReviewTarget(created.Data.Id, created.Data.Version)]), Ct);
            report.Data!.Succeeded.ShouldBe(1);
        }

        var visible = (await Service(learner).ListVisibleAsync(CefrLevel.B1, theme.Id, Ct)).Data!;
        visible.ShouldHaveSingleItem().HasText.ShouldBeFalse();
        (await Service(learner).ListVisibleAsync(CefrLevel.A1, theme.Id, Ct)).Data!.ShouldBeEmpty();
        (await Service(learner).GetVisibleAsync(created.Data.Id, Ct)).Data!.Url.ShouldBe("https://www.bbc.co.uk/learningenglish/episode");
    }

    [Fact]
    public async Task Create_RequiresAnHttpsLink_ExceptForAReading_WhichNeedsItsText()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var service = Service(TestActor.Admin);

        var noLink = await service.CreateAsync(Video(theme.Id, "A") with { Url = null }, Ct);
        var http = await service.CreateAsync(Video(theme.Id, "B") with { Url = "http://example.com/a" }, Ct);
        var readingWithoutText = await service.CreateAsync(Video(theme.Id, "C") with { Kind = ResourceKind.Reading, Url = null }, Ct);
        var reading = await service.CreateAsync(
            Video(theme.Id, ContentSamples.UniqueName("A day in London")) with { Kind = ResourceKind.Reading, Url = null, Text = "I woke up early." },
            Ct);

        FieldErrorOf(noLink, "url").ShouldBe(FieldErrorCodes.Required);
        FieldErrorOf(http, "url").ShouldBe(FieldErrorCodes.Invalid);
        FieldErrorOf(readingWithoutText, "text").ShouldBe(FieldErrorCodes.Required);
        reading.Data!.Status.ShouldBe(ContentStatus.Validated);
        reading.Data.Text.ShouldBe("I woke up early.");
    }

    [Fact]
    public async Task Update_ByTheAi_SendsTheResourceBackToReview_AndChecksTheVersion()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var created = (await Service(TestActor.Admin).CreateAsync(Video(theme.Id, ContentSamples.UniqueName("Talk")), Ct)).Data!;

        var stale = await Service(TestActor.Ai).UpdateAsync(created.Id, Video(theme.Id, created.Title) with { Version = created.Version + 1 }, Ct);
        var updated = await Service(TestActor.Ai).UpdateAsync(created.Id, Video(theme.Id, created.Title) with { DurationMinutes = 12, Version = created.Version }, Ct);

        stale.ErrorCode.ShouldBe(ContentErrorCodes.ConcurrentUpdate);
        updated.Data!.DurationMinutes.ShouldBe(12);
        updated.Data.Status.ShouldBe(ContentStatus.PendingReview);
        (await Service(TestActor.Ai).DeleteAsync(created.Id, Ct)).Success.ShouldBeTrue();
        (await Service(TestActor.Admin).GetAsync(created.Id, Ct)).ErrorCode.ShouldBe(ImmersionErrorCodes.NotFound);
    }

    [Fact]
    public async Task SaveWord_MatchingAnItem_PutsItsCardsInReview_FromAnInflectedForm()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var word = UniqueWord("stop");
        var item = await ContentSamples.AddItemAsync(database, theme.Id, word, Ct);
        var learner = await LearnerAsync();

        var saved = await Service(learner).SaveWordAsync(new SaveWordRequest($"{word}ed,", $"The bus {word}ed here.", null), Ct);

        saved.Data!.ItemId.ShouldBe(item.Id);
        saved.Data.ItemEnglish.ShouldBe(word);
        saved.Data.Word.ShouldBe($"{word}ed,");
        await using var context = database.CreateContext();
        (await context.ReviewCards.CountAsync(c => c.UserId == learner.Id && c.ItemId == item.Id, Ct)).ShouldBe(4);

        var again = await Service(learner).SaveWordAsync(new SaveWordRequest($"{word}ed", "Another sentence.", null), Ct);
        again.Data!.Id.ShouldBe(saved.Data.Id);
        (await context.ReviewCards.CountAsync(c => c.UserId == learner.Id && c.ItemId == item.Id, Ct)).ShouldBe(4);
    }

    [Fact]
    public async Task SaveWord_WithoutItem_IsKept_ThenLinkedOnceTheAiAddsIt()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var word = UniqueWord("bargain");
        var learner = await LearnerAsync();
        var other = await LearnerAsync();

        var saved = (await Service(learner).SaveWordAsync(new SaveWordRequest($"{word}s", $"Great {word}s at the market.", null), Ct)).Data!;
        await Service(other).SaveWordAsync(new SaveWordRequest(word, $"A real {word}.", null), Ct);
        clock.Advance(TimeSpan.FromMinutes(1));
        await Service(other).SaveWordAsync(new SaveWordRequest($"{word}s", $"More {word}s.", null), Ct);

        saved.ItemId.ShouldBeNull();
        var frequent = (await Service(TestActor.Ai).FrequentWordsAsync(100, Ct)).Data!;
        var top = frequent.Single(w => w.Word == $"{word}s");
        top.Learners.ShouldBe(2);
        top.Sentence.ShouldBe($"More {word}s.");
        top.Covered.ShouldBeFalse();

        var item = await ContentSamples.AddItemAsync(database, theme.Id, word, Ct);
        (await Service(TestActor.Ai).FrequentWordsAsync(100, Ct)).Data!.Single(w => w.Word == $"{word}s").Covered.ShouldBeTrue();

        var words = (await Service(learner).ListWordsAsync(Ct)).Data!;
        words.ShouldHaveSingleItem().ItemId.ShouldBe(item.Id);
        await using var context = database.CreateContext();
        (await context.ReviewCards.CountAsync(c => c.UserId == learner.Id && c.ItemId == item.Id, Ct)).ShouldBe(4);
    }

    [Fact]
    public async Task SaveWord_IgnoresItemsThatAreNotValidated_AndDeleteOnlyTouchesTheLearnersOwnWords()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var word = UniqueWord("draft");
        await ContentSamples.AddItemAsync(database, theme.Id, word, Ct, ContentStatus.PendingReview);
        var learner = await LearnerAsync();
        var other = await LearnerAsync();

        var saved = (await Service(learner).SaveWordAsync(new SaveWordRequest(word, $"A {word}.", null), Ct)).Data!;
        var invalid = await Service(learner).SaveWordAsync(new SaveWordRequest("…", "Sentence.", null), Ct);

        saved.ItemId.ShouldBeNull();
        FieldErrorOf(invalid, "word").ShouldBe(FieldErrorCodes.Invalid);
        (await Service(other).DeleteWordAsync(saved.Id, Ct)).ErrorCode.ShouldBe(ImmersionErrorCodes.WordNotFound);
        (await Service(learner).DeleteWordAsync(saved.Id, Ct)).Success.ShouldBeTrue();
        (await Service(learner).ListWordsAsync(Ct)).Data!.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("cats", "cat")]
    [InlineData("cities", "city")]
    [InlineData("watches", "watch")]
    [InlineData("running", "run")]
    [InlineData("making", "make")]
    [InlineData("liked", "like")]
    [InlineData("studied", "study")]
    [InlineData("john's", "john")]
    [InlineData("go", "to go")]
    public void WordForms_IncludeTheSimpleBaseForm(string word, string expected)
        => WordForms.Candidates(word).ShouldContain(expected);

    [Fact]
    public void WordForms_PutTheExactFormFirst()
        => WordForms.Candidates("glasses")[0].ShouldBe("glasses");

    private static string? FieldErrorOf(ApiResponse response, string field)
        => (response.Details as IReadOnlyDictionary<string, string>)?.GetValueOrDefault(field);

    private static SaveResourceRequest Video(Guid themeId, string title) => new(
        themeId, CefrLevel.B1, ResourceKind.Video, title, "https://www.bbc.co.uk/learningenglish/episode", "BBC Learning English",
        "Un épisode sur les habitudes de sommeil.", null, 6);

    private async Task<User> LearnerAsync()
    {
        await using var context = database.CreateContext();
        return await AccountSamples.CreateUserAsync(context, Ct);
    }

    private ImmersionService Service(User user) => Service(new TestActor(ActorType.User, user.Id));

    private ImmersionService Service(TestActor actor) => new(database.CreateContext(actor), actor, clock);
}
