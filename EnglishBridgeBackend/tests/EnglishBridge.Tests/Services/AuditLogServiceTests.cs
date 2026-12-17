using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class AuditLogServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_ForEntity_NewestFirstWithSnapshots()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Owner);
        var items = new ItemService(context, TestActor.Owner);
        var item = (await items.CreateAsync(
            new SaveItemRequest(theme.Id, CefrLevel.A1, ItemType.Word, "dog", "chien", null, null, [new BilingualText("A dog.", "Un chien.")]),
            ct)).Data!;
        await items.UpdateAsync(item.Id, new SaveItemRequest(theme.Id, CefrLevel.A2, ItemType.Word, "dog", "chien", null, null, [new BilingualText("A dog.", "Un chien.")], item.Version), ct);
        await items.DeleteAsync(item.Id, ct);

        var page = (await new AuditLogService(context).ListAsync(new AuditLogQuery(EntityId: item.Id), ct)).Data!;

        page.Meta.Total.ShouldBe(3);
        page.Data.Select(e => e.Action).ShouldBe([AuditAction.Deleted, AuditAction.Updated, AuditAction.Created]);
        page.Data[1].Before!.Value.GetProperty("level").GetString().ShouldBe("a1");
        page.Data[1].After!.Value.GetProperty("level").GetString().ShouldBe("a2");
        page.Data[0].After.ShouldBeNull();
        page.Data[2].Before.ShouldBeNull();
    }

    [Fact]
    public async Task List_FiltersByActorAndEntityType_AndCapsLimit()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Ai);
        await new ItemService(context, TestActor.Ai).CreateAsync(
            new SaveItemRequest(theme.Id, CefrLevel.B1, ItemType.Word, "ferret", "furet", null, null, [new BilingualText("A ferret.", "Un furet.")]),
            ct);
        var service = new AuditLogService(context);

        var ai = (await service.ListAsync(new AuditLogQuery(EntityType: "Item", ActorType: ActorType.Ai, Limit: 1000), ct)).Data!;

        ai.Meta.Limit.ShouldBe(AuditLogService.MaxPageSize);
        ai.Data.ShouldNotBeEmpty();
        ai.Data.ShouldAllBe(e => e.ActorType == ActorType.Ai && e.EntityType == "Item");
    }
}
