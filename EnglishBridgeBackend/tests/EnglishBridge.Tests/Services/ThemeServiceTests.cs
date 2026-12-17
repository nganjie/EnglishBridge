using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class ThemeServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_InUnknownDomain_IsParentNotFound()
    {
        await using var context = database.CreateContext(TestActor.Owner);

        var result = await new ThemeService(context).CreateAsync(new CreateThemeRequest(Guid.NewGuid(), "Maison", null), ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ParentNotFound);
    }

    [Fact]
    public async Task Create_NameTakenInSameDomainOnly()
    {
        var existing = await ContentSamples.CreateThemeAsync(database, ct);
        var otherDomain = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Owner);
        var service = new ThemeService(context);

        (await service.CreateAsync(new CreateThemeRequest(existing.DomainId, existing.Name.ToLowerInvariant(), null), ct))
            .ErrorCode.ShouldBe(ContentErrorCodes.NameTaken);

        var created = await service.CreateAsync(new CreateThemeRequest(otherDomain.DomainId, existing.Name, " Une description "), ct);
        created.Success.ShouldBeTrue();
        created.Data!.Position.ShouldBe(1);
        created.Data.Description.ShouldBe("Une description");
    }

    [Fact]
    public async Task Update_MovesThemeToEndOfOtherDomain()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var target = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Owner);

        var result = await new ThemeService(context).UpdateAsync(
            theme.Id,
            new UpdateThemeRequest(target.DomainId, theme.Name, null, false, theme.Version),
            ct);

        result.Success.ShouldBeTrue();
        result.Data!.DomainId.ShouldBe(target.DomainId);
        result.Data.Position.ShouldBe(1);
        result.Data.IsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task Delete_WithItems_IsRefused()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "kitchen", ct);
        await using var context = database.CreateContext(TestActor.Owner);

        (await new ThemeService(context).DeleteAsync(theme.Id, ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotEmpty);
    }

    [Fact]
    public async Task Reorder_ThemesOfDomain()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Owner);
        var service = new ThemeService(context);
        var second = (await service.CreateAsync(new CreateThemeRequest(theme.DomainId, "Second", null), ct)).Data!;

        (await service.ReorderAsync(theme.DomainId, new ReorderRequest([second.Id]), ct)).ErrorCode.ShouldBe(ContentErrorCodes.InvalidOrder);
        (await service.ReorderAsync(theme.DomainId, new ReorderRequest([second.Id, theme.Id]), ct)).Success.ShouldBeTrue();

        await using var check = database.CreateContext();
        (await check.Themes.Where(t => t.DomainId == theme.DomainId).OrderBy(t => t.Position).Select(t => t.Id).ToListAsync(ct))
            .ShouldBe([second.Id, theme.Id]);
    }
}
