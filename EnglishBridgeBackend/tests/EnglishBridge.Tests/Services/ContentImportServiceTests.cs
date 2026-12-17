using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class ContentImportServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static ImportItem Word(string english, ItemType type = ItemType.Word)
        => new(CefrLevel.A1, type, english, "traduction", null, null, [new BilingualText($"A {english}.", "Un.")]);

    private static ImportLesson Lesson(string title)
        => new(CefrLevel.A1, title, "Summary.", "Résumé.", "Explanation.", "Explication.", [new BilingualText("Example.", "Exemple.")], null);

    private static ImportDocument Document(string domain, string theme, params ImportItem[] items)
        => new([new ImportDomain(domain, [new ImportTheme(theme, null, items, [Lesson("Possessives")])])]);

    [Fact]
    public async Task Import_CreatesDomainThemeItemsAndLessons_WithJournal()
    {
        var domainName = ContentSamples.UniqueName("Import");
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ContentImportService(context, TestActor.Admin)
            .ImportAsync(Document(domainName, "Famille", Word("mother"), Word("father")), dryRun: false, ct);

        result.Success.ShouldBeTrue();
        result.Data!.Created.ShouldBe(new ImportCounts(1, 1, 2, 1));
        await using var check = database.CreateContext();
        var theme = await check.Themes.Include(t => t.Items).SingleAsync(t => t.Domain!.Name == domainName, ct);
        theme.Items.Select(i => i.English).ShouldBe(["mother", "father"], ignoreOrder: true);
        theme.Items.ShouldAllBe(i => i.Status == ContentStatus.Validated);
        (await check.AuditLog.CountAsync(e => e.EntityId == theme.Id, ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Import_DryRun_ReportsWithoutWriting()
    {
        var domainName = ContentSamples.UniqueName("DryRun");
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ContentImportService(context, TestActor.Admin)
            .ImportAsync(Document(domainName, "Maison", Word("roof")), dryRun: true, ct);

        result.Data!.DryRun.ShouldBeTrue();
        result.Data.Created.ShouldBe(new ImportCounts(1, 1, 1, 1));
        await using var check = database.CreateContext();
        (await check.Domains.AnyAsync(d => d.Name == domainName, ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Import_Replayed_SkipsEverything_IntoExistingDomainAndTheme()
    {
        var document = Document(ContentSamples.UniqueName("Replay"), "Corps", Word("arm"), Word("leg"));
        await using (var context = database.CreateContext(TestActor.Admin))
        {
            await new ContentImportService(context, TestActor.Admin).ImportAsync(document, dryRun: false, ct);
        }

        await using var again = database.CreateContext(TestActor.Admin);
        var result = await new ContentImportService(again, TestActor.Admin).ImportAsync(document, dryRun: false, ct);

        result.Data!.Created.ShouldBe(new ImportCounts(0, 0, 0, 0));
        result.Data.Skipped.Select(s => s.Path).ShouldBe(
            ["domains[0].themes[0].items[0]", "domains[0].themes[0].items[1]", "domains[0].themes[0].lessons[0]"]);
    }

    [Fact]
    public async Task Import_DuplicateInsideDocument_IsSkipped()
    {
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ContentImportService(context, TestActor.Admin).ImportAsync(
            Document(ContentSamples.UniqueName("Inner"), "Couleurs", Word("red"), Word("Red!"), Word("red", ItemType.Expression)),
            dryRun: false,
            ct);

        result.Data!.Created.Items.ShouldBe(2);
        result.Data.Skipped.Single().Label.ShouldBe("Red!");
    }

    [Fact]
    public async Task Import_ByAi_IsPendingReview()
    {
        var domainName = ContentSamples.UniqueName("Ai");
        await using var context = database.CreateContext(TestActor.Ai);

        await new ContentImportService(context, TestActor.Ai).ImportAsync(Document(domainName, "Animaux", Word("cat")), dryRun: false, ct);

        await using var check = database.CreateContext();
        (await check.Items.SingleAsync(i => i.Theme!.Domain!.Name == domainName, ct)).Status.ShouldBe(ContentStatus.PendingReview);
    }

    [Fact]
    public async Task Import_Invalid_WritesNothingAndListsPaths()
    {
        var domainName = ContentSamples.UniqueName("Invalid");
        var document = new ImportDocument(
        [
            new ImportDomain(domainName,
            [
                new ImportTheme("Ok", null, [Word("fine"), Word("nothing") with { Examples = [] }, Word("") with { Level = null }], null),
                new ImportTheme(" ", null, null, null),
            ]),
        ]);
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ContentImportService(context, TestActor.Admin).ImportAsync(document, dryRun: false, ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ImportInvalid);
        result.Data!.Errors.Select(e => $"{e.Path}:{e.Code}").ShouldBe(
        [
            "domains[0].themes[0].items[1].examples:content.example_required",
            "domains[0].themes[0].items[2].level:required",
            "domains[0].themes[0].items[2].english:required",
            "domains[0].themes[1].name:required",
        ]);
        await using var check = database.CreateContext();
        (await check.Domains.AnyAsync(d => d.Name == domainName, ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Import_EmptyDocument_IsInvalid()
    {
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ContentImportService(context, TestActor.Admin).ImportAsync(new ImportDocument(null), dryRun: false, ct);

        result.Data!.Errors.Single().Path.ShouldBe("domains");
    }

    [Fact]
    public async Task Import_KeepsAudioFields()
    {
        var domainName = ContentSamples.UniqueName("Audio");
        var word = Word("lead") with
        {
            HumanAudioUrl = "https://upload.wikimedia.org/wikipedia/commons/2/2b/En-uk-lead.oga",
            PronunciationCheckNeeded = true,
        };
        await using var context = database.CreateContext(TestActor.Admin);

        (await new ContentImportService(context, TestActor.Admin).ImportAsync(Document(domainName, "Métaux", word), dryRun: false, ct))
            .Success.ShouldBeTrue();

        await using var check = database.CreateContext();
        var item = await check.Items.SingleAsync(i => i.Theme!.Domain!.Name == domainName, ct);
        item.HumanAudioUrl.ShouldEndWith("En-uk-lead.oga");
        item.PronunciationCheckNeeded.ShouldBeTrue();
    }

    [Fact]
    public async Task Import_InvalidAudio_IsReportedWithItsPath()
    {
        var word = Word("lead") with { HumanAudioUrl = "https://example.com/lead.ogg" };
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ContentImportService(context, TestActor.Admin)
            .ImportAsync(Document(ContentSamples.UniqueName("BadAudio"), "Métaux", word), dryRun: true, ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ImportInvalid);
        result.Data!.Errors.ShouldContain(e => e.Path.EndsWith("human_audio_url", StringComparison.Ordinal) && e.Code == FieldErrorCodes.Invalid);
    }
}
