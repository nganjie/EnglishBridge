using System.Text.Json;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class AuditTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_FillsAuditColumnsAndWritesCreatedEntry()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 17, 10, 0, 0, TimeSpan.Zero));

        await using (var context = database.CreateContext(TestActor.Owner, clock))
        {
            context.Items.Add(ContentSamples.NewItem(theme.Id, "mother"));
            await context.SaveChangesAsync(ct);
        }

        await using var check = database.CreateContext();
        var item = await check.Items.SingleAsync(i => i.ThemeId == theme.Id, ct);
        item.CreatedAt.ShouldBe(clock.GetUtcNow());
        item.UpdatedAt.ShouldBe(clock.GetUtcNow());
        item.CreatedBy.ShouldBe(TestActor.OwnerId);
        item.Version.ShouldNotBe(0u);

        var entry = await check.AuditLog.SingleAsync(e => e.EntityId == item.Id, ct);
        entry.Action.ShouldBe(AuditAction.Created);
        entry.ActorType.ShouldBe(ActorType.User);
        entry.ActorId.ShouldBe(TestActor.OwnerId);
        entry.EntityType.ShouldBe("Item");
        entry.Before.ShouldBeNull();
        using var after = JsonDocument.Parse(entry.After!);
        after.RootElement.GetProperty("english").GetString().ShouldBe("mother");
        after.RootElement.GetProperty("type").GetString().ShouldBe("word");
        after.RootElement.GetProperty("examples")[0].GetProperty("french").GetString().ShouldBe("Exemple.");
    }

    [Fact]
    public async Task Update_WritesBeforeAndAfter()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "brother", ct);

        await using (var context = database.CreateContext(TestActor.Ai))
        {
            var loaded = await context.Items.SingleAsync(i => i.Id == item.Id, ct);
            loaded.French = "frère";
            loaded.Examples = [new BilingualText("My brother is tall.", "Mon frère est grand.")];
            await context.SaveChangesAsync(ct);
        }

        await using var check = database.CreateContext();
        var entry = await check.AuditLog.SingleAsync(e => e.EntityId == item.Id && e.Action == AuditAction.Updated, ct);
        entry.ActorType.ShouldBe(ActorType.Ai);
        using var before = JsonDocument.Parse(entry.Before!);
        using var after = JsonDocument.Parse(entry.After!);
        before.RootElement.GetProperty("french").GetString().ShouldBe("traduction");
        after.RootElement.GetProperty("french").GetString().ShouldBe("frère");
        before.RootElement.GetProperty("examples")[0].GetProperty("english").GetString().ShouldBe("Example with brother.");
        after.RootElement.GetProperty("examples")[0].GetProperty("english").GetString().ShouldBe("My brother is tall.");
    }

    [Fact]
    public async Task Remove_IsSoftDeleteWithDeletedEntry()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "sister", ct);

        await using (var context = database.CreateContext(TestActor.Owner))
        {
            context.Items.Remove(await context.Items.SingleAsync(i => i.Id == item.Id, ct));
            await context.SaveChangesAsync(ct);
        }

        await using var check = database.CreateContext();
        (await check.Items.AnyAsync(i => i.Id == item.Id, ct)).ShouldBeFalse();
        var row = await check.Items.IgnoreQueryFilters().SingleAsync(i => i.Id == item.Id, ct);
        row.DeletedAt.ShouldNotBeNull();
        var entry = await check.AuditLog.SingleAsync(e => e.EntityId == item.Id && e.Action == AuditAction.Deleted, ct);
        entry.Before.ShouldNotBeNull();
        entry.After.ShouldBeNull();
    }

    [Fact]
    public async Task WithoutActor_ActorIsSystem()
    {
        await using (var context = database.CreateContext())
        {
            context.Domains.Add(new() { Name = ContentSamples.UniqueName("Système") });
            await context.SaveChangesAsync(ct);
        }

        await using var check = database.CreateContext();
        var entry = await check.AuditLog.Where(e => e.EntityType == "Domain").OrderByDescending(e => e.OccurredAt).FirstAsync(ct);
        entry.ActorType.ShouldBe(ActorType.System);
        entry.ActorId.ShouldBeNull();
    }

    [Fact]
    public async Task StaleVersion_ThrowsConcurrencyException()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "uncle", ct);

        await using var first = database.CreateContext(TestActor.Owner);
        await using var second = database.CreateContext(TestActor.Owner);
        var a = await first.Items.SingleAsync(i => i.Id == item.Id, ct);
        var b = await second.Items.SingleAsync(i => i.Id == item.Id, ct);
        a.French = "oncle";
        await first.SaveChangesAsync(ct);
        b.French = "tonton";

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync(ct));
    }
}
