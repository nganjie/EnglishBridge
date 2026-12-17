using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class DomainServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_PlacesDomainLast()
    {
        await using var context = database.CreateContext(TestActor.Owner);
        var service = new DomainService(context);

        var first = await service.CreateAsync(new CreateDomainRequest(ContentSamples.UniqueName("A")), ct);
        var second = await service.CreateAsync(new CreateDomainRequest("  " + ContentSamples.UniqueName("B") + " "), ct);

        first.Success.ShouldBeTrue();
        second.Data!.Position.ShouldBeGreaterThan(first.Data!.Position);
        second.Data.Name.ShouldNotStartWith(" ");
        second.Data.IsActive.ShouldBeTrue();
        second.Data.Themes.ShouldBeEmpty();
    }

    [Fact]
    public async Task Create_NameTakenIgnoringCase_IsRefused()
    {
        await using var context = database.CreateContext(TestActor.Owner);
        var service = new DomainService(context);
        var name = ContentSamples.UniqueName("Voyage");
        await service.CreateAsync(new CreateDomainRequest(name), ct);

        var result = await service.CreateAsync(new CreateDomainRequest(name.ToUpperInvariant()), ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.NameTaken);
    }

    [Fact]
    public async Task Create_EmptyName_IsInvalid()
    {
        await using var context = database.CreateContext(TestActor.Owner);

        var result = await new DomainService(context).CreateAsync(new CreateDomainRequest(" "), ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
        result.Details.ShouldBeAssignableTo<IReadOnlyDictionary<string, string>>()!["name"].ShouldBe(FieldErrorCodes.Required);
    }

    [Fact]
    public async Task Update_RenamesAndDeactivates_WithCurrentVersion()
    {
        await using var context = database.CreateContext(TestActor.Owner);
        var service = new DomainService(context);
        var created = (await service.CreateAsync(new CreateDomainRequest(ContentSamples.UniqueName("Old")), ct)).Data!;
        var newName = ContentSamples.UniqueName("New");

        var result = await service.UpdateAsync(created.Id, new UpdateDomainRequest(newName, false, created.Version), ct);

        result.Success.ShouldBeTrue();
        result.Data!.Name.ShouldBe(newName);
        result.Data.IsActive.ShouldBeFalse();
        result.Data.Version.ShouldNotBe(created.Version);
    }

    [Fact]
    public async Task Update_StaleVersion_IsConcurrentUpdate()
    {
        await using var context = database.CreateContext(TestActor.Owner);
        var service = new DomainService(context);
        var created = (await service.CreateAsync(new CreateDomainRequest(ContentSamples.UniqueName("V")), ct)).Data!;
        await service.UpdateAsync(created.Id, new UpdateDomainRequest(ContentSamples.UniqueName("V1"), true, created.Version), ct);

        await using var other = database.CreateContext(TestActor.Owner);
        var result = await new DomainService(other).UpdateAsync(created.Id, new UpdateDomainRequest(ContentSamples.UniqueName("V2"), true, created.Version), ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ConcurrentUpdate);
    }

    [Fact]
    public async Task Update_Unknown_IsNotFound()
    {
        await using var context = database.CreateContext(TestActor.Owner);

        var result = await new DomainService(context).UpdateAsync(Guid.NewGuid(), new UpdateDomainRequest("x", true, 1), ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
    }

    [Fact]
    public async Task Delete_WithThemes_IsRefused_ThenAllowedOnceEmpty()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Owner);
        var service = new DomainService(context);

        (await service.DeleteAsync(theme.DomainId, ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotEmpty);

        (await new ThemeService(context).DeleteAsync(theme.Id, ct)).Success.ShouldBeTrue();
        (await service.DeleteAsync(theme.DomainId, ct)).Success.ShouldBeTrue();
        (await context.Domains.AnyAsync(d => d.Id == theme.DomainId, ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Reorder_RequiresExactListAndAppliesIt()
    {
        await using var context = database.CreateContext(TestActor.Owner);
        var service = new DomainService(context);
        await service.CreateAsync(new CreateDomainRequest(ContentSamples.UniqueName("R")), ct);
        var ids = await context.Domains.OrderBy(d => d.Position).Select(d => d.Id).ToListAsync(ct);

        (await service.ReorderAsync(new ReorderRequest(ids.Skip(1).ToList()), ct)).ErrorCode.ShouldBe(ContentErrorCodes.InvalidOrder);
        (await service.ReorderAsync(new ReorderRequest([.. ids, ids[0]]), ct)).ErrorCode.ShouldBe(ContentErrorCodes.InvalidOrder);

        var reversed = Enumerable.Reverse(ids).ToList();
        (await service.ReorderAsync(new ReorderRequest(reversed), ct)).Success.ShouldBeTrue();

        await using var check = database.CreateContext();
        (await check.Domains.OrderBy(d => d.Position).Select(d => d.Id).ToListAsync(ct)).ShouldBe(reversed);
    }

    [Fact]
    public async Task Catalog_ShowsActiveContentAndValidatedCountsOnly()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var hidden = await ContentSamples.CreateThemeAsync(database, ct, active: false);
        await ContentSamples.AddItemAsync(database, theme.Id, "father", ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "cousin", ct, ContentStatus.PendingReview);
        await ContentSamples.AddItemAsync(database, hidden.Id, "nephew", ct);
        await ContentSamples.AddLessonAsync(database, theme.Id, CefrLevel.B1, ct);
        await ContentSamples.AddLessonAsync(database, theme.Id, CefrLevel.B1, ct, ContentStatus.PendingReview);

        await using var context = database.CreateContext();
        var catalog = (await new DomainService(context).GetCatalogAsync(ct)).Data!;

        var themeDto = catalog.SelectMany(d => d.Themes).Single(t => t.Id == theme.Id);
        themeDto.ItemCounts.ShouldBe([new LevelCountDto(CefrLevel.A1, 1)]);
        themeDto.LessonCounts.ShouldBe([new LevelCountDto(CefrLevel.B1, 1)]);
        catalog.SelectMany(d => d.Themes).ShouldNotContain(t => t.Id == hidden.Id);
    }

    [Fact]
    public async Task Tree_IncludesInactiveThemesWithCounts()
    {
        var hidden = await ContentSamples.CreateThemeAsync(database, ct, active: false);
        await ContentSamples.AddItemAsync(database, hidden.Id, "grandson", ct, ContentStatus.PendingReview);

        await using var context = database.CreateContext();
        var tree = (await new DomainService(context).GetTreeAsync(ct)).Data!;

        var themeDto = tree.SelectMany(d => d.Themes).Single(t => t.Id == hidden.Id);
        themeDto.IsActive.ShouldBeFalse();
        themeDto.ItemCount.ShouldBe(1);
    }
}
