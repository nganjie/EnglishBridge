using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class AuditUndoTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static SaveItemRequest Dog(Guid themeId, CefrLevel level, uint? version = null)
        => new(themeId, level, ItemType.Word, "dog", "chien", null, null, [new BilingualText("A dog.", "Un chien.")], version);

    private async Task<List<AuditLogEntryDto>> JournalAsync(Guid entityId)
    {
        await using var context = database.CreateContext(TestActor.Admin);
        return (await new AuditLogService(context).ListAsync(new AuditLogQuery(EntityId: entityId), ct)).Data!.Data.ToList();
    }

    [Fact]
    public async Task Undo_Update_RestoresPreviousValues_AndIsJournaled()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        Guid id;
        await using (var context = database.CreateContext(TestActor.Ai))
        {
            var items = new ItemService(context, TestActor.Ai);
            var item = (await items.CreateAsync(Dog(theme.Id, CefrLevel.A1), ct)).Data!;
            await items.UpdateAsync(item.Id, Dog(theme.Id, CefrLevel.B1, item.Version) with { French = "toutou" }, ct);
            id = item.Id;
        }

        var journal = await JournalAsync(id);
        journal.Select(e => e.CanUndo).ShouldBe([true, false]);

        await using (var context = database.CreateContext(TestActor.Admin))
        {
            (await new AuditLogService(context).UndoAsync(journal[0].Id, ct)).Success.ShouldBeTrue();
        }

        await using (var context = database.CreateContext(TestActor.Admin))
        {
            var item = await context.Items.SingleAsync(i => i.Id == id, ct);
            item.Level.ShouldBe(CefrLevel.A1);
            item.French.ShouldBe("chien");
            item.Examples.Single().English.ShouldBe("A dog.");
        }

        journal = await JournalAsync(id);
        journal.Count.ShouldBe(3);
        journal[0].ActorType.ShouldBe(ActorType.User);
        journal[0].Action.ShouldBe(AuditAction.Updated);
        journal.Select(e => e.CanUndo).ShouldBe([true, false, false]);
    }

    [Fact]
    public async Task Undo_Delete_RestoresContent_ThenUndoRestoreDeletesAgain()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "cat", ct);
        await using (var context = database.CreateContext(TestActor.Admin))
        {
            (await new ItemService(context, TestActor.Admin).DeleteAsync(item.Id, ct)).Success.ShouldBeTrue();
        }

        await using (var context = database.CreateContext(TestActor.Admin))
        {
            (await new AuditLogService(context).UndoAsync((await JournalAsync(item.Id))[0].Id, ct)).Success.ShouldBeTrue();
        }

        await using (var context = database.CreateContext(TestActor.Admin))
        {
            (await context.Items.AnyAsync(i => i.Id == item.Id, ct)).ShouldBeTrue();
        }

        var journal = await JournalAsync(item.Id);
        journal[0].Action.ShouldBe(AuditAction.Restored);

        await using (var context = database.CreateContext(TestActor.Admin))
        {
            (await new AuditLogService(context).UndoAsync(journal[0].Id, ct)).Success.ShouldBeTrue();
            (await context.Items.AnyAsync(i => i.Id == item.Id, ct)).ShouldBeFalse();
        }
    }

    [Fact]
    public async Task Undo_Create_DeletesContent_ButNotAThemeWithContent()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "bird", ct);

        await using var context = database.CreateContext(TestActor.Admin);
        var service = new AuditLogService(context);
        var themeCreated = (await JournalAsync(theme.Id)).Single(e => e.Action == AuditAction.Created);
        (await service.UndoAsync(themeCreated.Id, ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotEmpty);

        (await service.UndoAsync((await JournalAsync(item.Id))[0].Id, ct)).Success.ShouldBeTrue();
        (await context.Items.AnyAsync(i => i.Id == item.Id, ct)).ShouldBeFalse();
        (await JournalAsync(item.Id))[0].Action.ShouldBe(AuditAction.Deleted);
    }

    [Fact]
    public async Task Undo_Refused_WhenNotLatest_OrParentGone()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "fish", ct);
        await using (var context = database.CreateContext(TestActor.Admin))
        {
            (await new ItemService(context, TestActor.Admin).DeleteAsync(item.Id, ct)).Success.ShouldBeTrue();
            (await new ThemeService(context).DeleteAsync(theme.Id, ct)).Success.ShouldBeTrue();
        }

        var journal = await JournalAsync(item.Id);
        await using (var context = database.CreateContext(TestActor.Admin))
        {
            var service = new AuditLogService(context);
            (await service.UndoAsync(journal[1].Id, ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotLatest);
            (await service.UndoAsync(journal[0].Id, ct)).ErrorCode.ShouldBe(ContentErrorCodes.ParentNotFound);
            (await service.UndoAsync(Guid.NewGuid(), ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
        }
    }
}
