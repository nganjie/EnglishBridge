using EnglishBridge.Api.Services;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

/// <summary>Le seed n'agit que sur une base sans aucun domaine : il a sa propre base temporaire.</summary>
public sealed class ContentSeedServiceTests : IAsyncLifetime
{
    private readonly TestDatabaseFixture database = new();
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => database.InitializeAsync();

    public ValueTask DisposeAsync() => database.DisposeAsync();

    [Fact]
    public async Task Seed_EmptyDatabase_CreatesDomainsAndThemesInOrder()
    {
        await using var context = database.CreateContext();

        (await new ContentSeedService(context).SeedAsync(ct)).ShouldBeTrue();

        var domains = await context.Domains.Include(d => d.Themes).OrderBy(d => d.Position).ToListAsync(ct);
        domains.Count.ShouldBe(6);
        domains.Sum(d => d.Themes.Count).ShouldBe(42);
        domains[0].Name.ShouldBe("Fondamentaux");
        domains[1].Themes.OrderBy(t => t.Position).Select(t => t.Name).First().ShouldBe("Salutations");
    }

    [Fact]
    public async Task Seed_Replayed_CreatesNothing()
    {
        await using (var context = database.CreateContext())
        {
            await new ContentSeedService(context).SeedAsync(ct);
        }

        await using var again = database.CreateContext();
        (await new ContentSeedService(again).SeedAsync(ct)).ShouldBeFalse();
        (await again.Domains.CountAsync(ct)).ShouldBe(6);
    }

    [Fact]
    public async Task Seed_AfterAllDomainsDeleted_DoesNotRecreate()
    {
        await using (var context = database.CreateContext())
        {
            await new ContentSeedService(context).SeedAsync(ct);
            context.Themes.RemoveRange(await context.Themes.ToListAsync(ct));
            context.Domains.RemoveRange(await context.Domains.ToListAsync(ct));
            await context.SaveChangesAsync(ct);
        }

        await using var again = database.CreateContext();
        (await new ContentSeedService(again).SeedAsync(ct)).ShouldBeFalse();
        (await again.Domains.CountAsync(ct)).ShouldBe(0);
    }
}
