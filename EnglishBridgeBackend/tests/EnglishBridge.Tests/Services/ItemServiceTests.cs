using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class ItemServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static SaveItemRequest Request(Guid themeId, string english, ItemType type = ItemType.Word, uint? version = null)
        => new(themeId, CefrLevel.A1, type, english, "traduction", "/fəʊn/", null, [new BilingualText($"I use {english}.", "J'utilise.")], version);

    [Fact]
    public async Task Create_ByOwner_IsValidatedManual()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ItemService(context, TestActor.Admin).CreateAsync(Request(theme.Id, " table "), ct);

        result.Success.ShouldBeTrue();
        result.Data!.English.ShouldBe("table");
        result.Data.Status.ShouldBe(ContentStatus.Validated);
        result.Data.Source.ShouldBe(ContentSource.Manual);
        result.Data.Examples.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Create_ByAi_IsPendingReview()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Ai);

        var result = await new ItemService(context, TestActor.Ai).CreateAsync(Request(theme.Id, "chair"), ct);

        result.Data!.Status.ShouldBe(ContentStatus.PendingReview);
        result.Data.Source.ShouldBe(ContentSource.Ai);
    }

    [Fact]
    public async Task Create_DuplicateInTheme_ReturnsExisting_ButOtherThemeAccepted()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var other = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ItemService(context, TestActor.Admin);
        var first = (await service.CreateAsync(Request(theme.Id, "I’m fine"), ct)).Data!;

        var duplicate = await service.CreateAsync(Request(theme.Id, "i'm FINE!"), ct);
        var elsewhere = await service.CreateAsync(Request(other.Id, "I'm fine"), ct);
        var otherType = await service.CreateAsync(Request(theme.Id, "I'm fine", ItemType.Expression), ct);

        duplicate.ErrorCode.ShouldBe(ContentErrorCodes.Duplicate);
        duplicate.Data!.Id.ShouldBe(first.Id);
        elsewhere.Success.ShouldBeTrue();
        otherType.Success.ShouldBeTrue();
    }

    [Fact]
    public async Task Create_WithoutExample_IsRefused()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ItemService(context, TestActor.Admin).CreateAsync(Request(theme.Id, "lamp") with { Examples = [] }, ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ExampleRequired);
    }

    [Fact]
    public async Task Create_MissingFields_ListsEachField()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var request = new SaveItemRequest(theme.Id, null, ItemType.Word, "", null, null, null, [new BilingualText("", "x")]);

        var result = await new ItemService(context, TestActor.Admin).CreateAsync(request, ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
        var details = result.Details.ShouldBeAssignableTo<IReadOnlyDictionary<string, string>>()!;
        details.Keys.ShouldBe(["level", "english", "french", "examples[0].english"], ignoreOrder: true);
    }

    [Fact]
    public async Task Create_InUnknownTheme_IsParentNotFound()
    {
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ItemService(context, TestActor.Admin).CreateAsync(Request(Guid.NewGuid(), "sofa"), ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ParentNotFound);
    }

    [Fact]
    public async Task Update_ReplacesExamples_AndDetectsDuplicate()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ItemService(context, TestActor.Admin);
        await service.CreateAsync(Request(theme.Id, "door"), ct);
        var window = (await service.CreateAsync(Request(theme.Id, "window"), ct)).Data!;

        var renamed = await service.UpdateAsync(
            window.Id,
            Request(theme.Id, "windows", version: window.Version) with
            {
                Examples = [new BilingualText("Open the windows.", "Ouvre les fenêtres."), new BilingualText("Two windows.", "Deux fenêtres.")],
            },
            ct);
        var clash = await service.UpdateAsync(window.Id, Request(theme.Id, "Door", version: renamed.Data!.Version), ct);

        renamed.Data.English.ShouldBe("windows");
        renamed.Data.Examples.Count.ShouldBe(2);
        clash.ErrorCode.ShouldBe(ContentErrorCodes.Duplicate);
    }

    [Fact]
    public async Task Update_WithoutVersion_IsInvalid_AndStaleVersionIsConflict()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ItemService(context, TestActor.Admin);
        var item = (await service.CreateAsync(Request(theme.Id, "roof"), ct)).Data!;
        await service.UpdateAsync(item.Id, Request(theme.Id, "roof", version: item.Version) with { French = "toit" }, ct);

        (await service.UpdateAsync(item.Id, Request(theme.Id, "roof"), ct)).ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);

        await using var other = database.CreateContext(TestActor.Admin);
        (await new ItemService(other, TestActor.Admin).UpdateAsync(item.Id, Request(theme.Id, "roof", version: item.Version), ct))
            .ErrorCode.ShouldBe(ContentErrorCodes.ConcurrentUpdate);
    }

    [Fact]
    public async Task Delete_HidesItem()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "garden", ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ItemService(context, TestActor.Admin);

        (await service.DeleteAsync(item.Id, ct)).Success.ShouldBeTrue();

        (await service.GetAsync(item.Id, ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
        (await service.DeleteAsync(item.Id, ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
    }

    [Fact]
    public async Task List_FiltersAndPaginates()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        foreach (var word in new[] { "apple", "apricot", "banana" })
        {
            await ContentSamples.AddItemAsync(database, theme.Id, word, ct);
        }

        await ContentSamples.AddItemAsync(database, theme.Id, "april", ct, ContentStatus.PendingReview);
        await using var context = database.CreateContext();
        var service = new ItemService(context, TestActor.Admin);

        var page = (await service.ListAsync(new ItemQuery(ThemeId: theme.Id, Q: "AP", Limit: 2), ct)).Data!;
        var pending = (await service.ListAsync(new ItemQuery(ThemeId: theme.Id, Status: ContentStatus.PendingReview), ct)).Data!;
        var capped = (await service.ListAsync(new ItemQuery(ThemeId: theme.Id, Limit: 5000), ct)).Data!;

        page.Meta.Total.ShouldBe(3);
        page.Data.Select(i => i.English).ShouldBe(["apple", "apricot"]);
        pending.Data.Single().English.ShouldBe("april");
        capped.Meta.Limit.ShouldBe(ItemService.MaxPageSize);
    }

    [Fact]
    public async Task ValidatedForTheme_HidesPendingAndInactiveTheme()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var inactive = await ContentSamples.CreateThemeAsync(database, ct, active: false);
        await ContentSamples.AddItemAsync(database, theme.Id, "bread", ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "butter", ct, ContentStatus.PendingReview);
        await using var context = database.CreateContext();
        var service = new ItemService(context, TestActor.Admin);

        (await service.GetValidatedForThemeAsync(theme.Id, CefrLevel.A1, ct)).Data!.Select(i => i.English).ShouldBe(["bread"]);
        (await service.GetValidatedForThemeAsync(theme.Id, CefrLevel.B1, ct)).Data!.ShouldBeEmpty();
        (await service.GetValidatedForThemeAsync(inactive.Id, null, ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
    }

    private const string WikimediaAudio = "https://upload.wikimedia.org/wikipedia/commons/a/a1/En-uk-mother.ogg";

    [Fact]
    public async Task Create_WithHumanAudioAndPronunciationFlag_KeepsBoth()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ItemService(context, TestActor.Admin).CreateAsync(
            Request(theme.Id, "read") with { HumanAudioUrl = $"  {WikimediaAudio} ", PronunciationCheckNeeded = true }, ct);

        result.Data!.HumanAudioUrl.ShouldBe(WikimediaAudio);
        result.Data.PronunciationCheckNeeded.ShouldBeTrue();
    }

    [Theory]
    [InlineData("http://upload.wikimedia.org/wikipedia/commons/a/a1/En-uk-mother.ogg")]
    [InlineData("https://example.com/mother.ogg")]
    [InlineData("https://upload.wikimedia.org.example.com/mother.ogg")]
    [InlineData("https://upload.wikimedia.org/wikipedia/commons/a/a1/En-uk-mother.png")]
    [InlineData("upload.wikimedia.org/mother.ogg")]
    public async Task Create_WithAudioOutsideWikimedia_IsRefused(string url)
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ItemService(context, TestActor.Admin).CreateAsync(
            Request(theme.Id, "live") with { HumanAudioUrl = url }, ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
        result.Details.ShouldBeAssignableTo<IReadOnlyDictionary<string, string>>()!["human_audio_url"].ShouldBe(FieldErrorCodes.Invalid);
    }

    [Fact]
    public async Task Update_WithoutAudioFields_ClearsThem()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ItemService(context, TestActor.Admin);
        var item = (await service.CreateAsync(
            Request(theme.Id, "lead") with { HumanAudioUrl = WikimediaAudio, PronunciationCheckNeeded = true }, ct)).Data!;

        var updated = await service.UpdateAsync(item.Id, Request(theme.Id, "lead", version: item.Version), ct);

        updated.Data!.HumanAudioUrl.ShouldBeNull();
        updated.Data.PronunciationCheckNeeded.ShouldBeFalse();
    }

    private const string WikimediaImage = "https://upload.wikimedia.org/wikipedia/commons/1/15/Red_Apple.jpg";

    [Fact]
    public async Task Create_WithImage_KeepsTheLinkAndCredit_AndAnUpdateWithoutItClearsBoth()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ItemService(context, TestActor.Admin);

        var item = (await service.CreateAsync(
            Request(theme.Id, "apple") with { ImageUrl = $" {WikimediaImage} ", ImageCredit = " Abhijit Tembhekar, CC BY 2.0 " }, ct)).Data!;

        item.ImageUrl.ShouldBe(WikimediaImage);
        item.ImageCredit.ShouldBe("Abhijit Tembhekar, CC BY 2.0");
        var updated = (await service.UpdateAsync(item.Id, Request(theme.Id, "apple", version: item.Version), ct)).Data!;
        (updated.ImageUrl, updated.ImageCredit).ShouldBe((null, null));
    }

    [Theory]
    [InlineData("https://example.com/apple.jpg", "Jane, CC0", "image_url")]
    [InlineData("https://upload.wikimedia.org/wikipedia/commons/a/a1/En-uk-mother.ogg", "Jane, CC0", "image_url")]
    [InlineData(WikimediaImage, null, "image_credit")]
    public async Task Create_WithAnInvalidImage_IsRefused(string url, string? credit, string field)
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ItemService(context, TestActor.Admin).CreateAsync(
            Request(theme.Id, "pear") with { ImageUrl = url, ImageCredit = credit }, ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
        result.Details.ShouldBeAssignableTo<IReadOnlyDictionary<string, string>>()!.ShouldContainKey(field);
    }
}
