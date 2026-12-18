using EnglishBridge.Api.Services;
using EnglishBridge.Entities;
using EnglishBridge.Models.Ai;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class AiContentServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static AiContentService Service(EnglishBridgeDataContext context)
        => new(context, new DomainService(context), new ItemService(context, TestActor.Ai));

    private static NewItemRequest NewItem(string? english, ItemType? type = ItemType.Word, bool withExample = true)
        => new(type, english, "traduction", null, null, withExample ? [new BilingualText($"I see {english}.", "Je vois.")] : []);

    [Fact]
    public async Task Catalog_IncludesInactiveThemes_AndCountsByLevelAndStatus()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct, active: false);
        await ContentSamples.AddItemAsync(database, theme.Id, "cat", ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "dog", ct, ContentStatus.PendingReview);
        await ContentSamples.AddItemAsync(database, theme.Id, "cow", ct, ContentStatus.PendingReview);
        await ContentSamples.AddExerciseAsync(database, theme.Id, ct, ContentStatus.PendingReview);
        await using var context = database.CreateContext(TestActor.Ai);

        var result = await Service(context).GetCatalogAsync(ct);

        result.Success.ShouldBeTrue();
        var found = result.Data!.SelectMany(d => d.Themes).Single(t => t.Id == theme.Id);
        found.IsActive.ShouldBeFalse();
        found.Counts.ShouldContain(new ContentCountDto(CefrLevel.A1, ContentStatus.Validated, 1, 0));
        found.Counts.ShouldContain(new ContentCountDto(CefrLevel.A1, ContentStatus.PendingReview, 2, 0, 1));
    }

    [Fact]
    public async Task ThemeContent_ReturnsAllStatuses_FilteredByLevel()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "cat", ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "dog", ct, ContentStatus.Rejected);
        await ContentSamples.AddExerciseAsync(database, theme.Id, ct, ContentStatus.PendingReview);
        await using var context = database.CreateContext(TestActor.Ai);

        var all = await Service(context).GetThemeContentAsync(theme.Id, null, ct);
        var b2 = await Service(context).GetThemeContentAsync(theme.Id, CefrLevel.B2, ct);

        all.Data!.Items.Select(i => i.English).ShouldBe(["cat", "dog"], ignoreOrder: true);
        all.Data.ThemeName.ShouldBe(theme.Name);
        all.Data.Exercises.ShouldHaveSingleItem();
        b2.Data!.Items.ShouldBeEmpty();
        b2.Data.Exercises.ShouldBeEmpty();
    }

    [Fact]
    public async Task ThemeContent_UnknownTheme_IsNotFound()
    {
        await using var context = database.CreateContext(TestActor.Ai);

        var result = await Service(context).GetThemeContentAsync(Guid.NewGuid(), null, ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
    }

    [Fact]
    public async Task AddItems_ReportsCreatedDuplicateAndInvalid_ItemByItem()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "horse", ct, ContentStatus.Rejected);
        await using var context = database.CreateContext(TestActor.Ai);

        var result = await Service(context).AddItemsAsync(theme.Id, new AddItemsRequest(CefrLevel.A1,
        [
            NewItem("sheep"),
            NewItem("Horse"),
            NewItem("goat", withExample: false),
            NewItem("SHEEP"),
        ]), ct);

        result.Success.ShouldBeTrue();
        var report = result.Data!;
        (report.Created, report.Duplicates, report.Invalid).ShouldBe((1, 2, 1));
        report.Results[0].Outcome.ShouldBe(AddItemOutcome.Created);
        report.Results[0].Item!.Status.ShouldBe(ContentStatus.PendingReview);
        report.Results[1].Outcome.ShouldBe(AddItemOutcome.Duplicate);
        report.Results[1].Item!.Status.ShouldBe(ContentStatus.Rejected);
        report.Results[2].Outcome.ShouldBe(AddItemOutcome.Invalid);
        report.Results[2].ErrorCode.ShouldNotBeNull();
        report.Results[3].Outcome.ShouldBe(AddItemOutcome.Duplicate);
        report.Results[3].Item!.Id.ShouldBe(report.Results[0].Item!.Id);
    }

    [Fact]
    public async Task AddItems_MoreThan50_IsRefusedWithoutCreatingAnything()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Ai);
        var items = Enumerable.Range(0, 51).Select(i => NewItem($"word{i}")).ToList();

        var result = await Service(context).AddItemsAsync(theme.Id, new AddItemsRequest(CefrLevel.A1, items), ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
        context.Items.Count(i => i.ThemeId == theme.Id).ShouldBe(0);
    }

    [Fact]
    public async Task AddItems_MissingLevelOrItems_IsInvalid()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Ai);

        var result = await Service(context).AddItemsAsync(theme.Id, new AddItemsRequest(null, null), ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
        var details = result.Details.ShouldBeAssignableTo<IReadOnlyDictionary<string, string>>()!;
        details.Keys.ShouldBe(["level", "items"], ignoreOrder: true);
    }

    [Fact]
    public async Task AddItems_UnknownTheme_IsNotFound()
    {
        await using var context = database.CreateContext(TestActor.Ai);

        var result = await Service(context).AddItemsAsync(Guid.NewGuid(), new AddItemsRequest(CefrLevel.A1, [NewItem("x")]), ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
    }

    [Fact]
    public async Task AddItems_WithAudio_KeepsValidLink_AndReportsInvalidOne()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Ai);

        var result = await Service(context).AddItemsAsync(theme.Id, new AddItemsRequest(CefrLevel.A1,
        [
            NewItem("aunt") with { HumanAudioUrl = "https://upload.wikimedia.org/wikipedia/commons/1/1a/En-us-aunt.ogg", PronunciationCheckNeeded = true },
            NewItem("uncle") with { HumanAudioUrl = "https://example.com/uncle.mp3" },
        ]), ct);

        var report = result.Data!;
        report.Results[0].Item!.HumanAudioUrl.ShouldEndWith("En-us-aunt.ogg");
        report.Results[0].Item!.PronunciationCheckNeeded.ShouldBeTrue();
        report.Results[1].Outcome.ShouldBe(AddItemOutcome.Invalid);
        report.Results[1].Details.ShouldBeAssignableTo<IReadOnlyDictionary<string, string>>()!["human_audio_url"].ShouldBe(FieldErrorCodes.Invalid);
    }
}
