using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

/// <summary>La règle anti-doublon tient en base, même si un service la contourne.</summary>
[Collection(DatabaseTestGroup.Name)]
public sealed class ItemConstraintTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task SameNormalizedTextAndTypeInTheme_IsRejected()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "I’m fine", ct);

        await using var context = database.CreateContext(TestActor.Admin);
        context.Items.Add(ContentSamples.NewItem(theme.Id, "i'm  FINE"));

        await Should.ThrowAsync<DbUpdateException>(() => context.SaveChangesAsync(ct));
    }

    [Fact]
    public async Task SameTextInOtherThemeOrOtherType_IsAccepted()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var other = await ContentSamples.CreateThemeAsync(database, ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "bank", ct);

        await using var context = database.CreateContext(TestActor.Admin);
        context.Items.Add(ContentSamples.NewItem(other.Id, "bank"));
        context.Items.Add(ContentSamples.NewItem(theme.Id, "bank", ItemType.Expression));

        await context.SaveChangesAsync(ct);
    }

    [Fact]
    public async Task SameTextAfterSoftDelete_IsAccepted()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "aunt", ct);

        await using var context = database.CreateContext(TestActor.Admin);
        context.Items.Remove(await context.Items.SingleAsync(i => i.Id == item.Id, ct));
        await context.SaveChangesAsync(ct);
        context.Items.Add(ContentSamples.NewItem(theme.Id, "aunt"));

        await context.SaveChangesAsync(ct);
    }
}
