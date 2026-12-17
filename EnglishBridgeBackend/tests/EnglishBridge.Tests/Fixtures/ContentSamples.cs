using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>
/// Données de test isolées : chaque appel crée un domaine et un thème aux noms uniques,
/// car toutes les classes de tests partagent la même base temporaire.
/// </summary>
public static class ContentSamples
{
    public static string UniqueName(string prefix) => $"{prefix} {Guid.NewGuid():N}";

    public static async Task<Theme> CreateThemeAsync(TestDatabaseFixture database, CancellationToken ct, bool active = true)
    {
        await using var context = database.CreateContext(TestActor.Owner);
        var domain = new Domain { Name = UniqueName("Domaine"), Position = 1000 };
        var theme = new Theme { Domain = domain, Name = UniqueName("Thème"), Position = 0, IsActive = active };
        context.Themes.Add(theme);
        await context.SaveChangesAsync(ct);
        return theme;
    }

    public static Item NewItem(Guid themeId, string english, ItemType type = ItemType.Word, ContentStatus status = ContentStatus.Validated)
        => new()
        {
            ThemeId = themeId,
            Level = CefrLevel.A1,
            Type = type,
            English = english,
            French = "traduction",
            Status = status,
            Source = ContentSource.Manual,
            Examples = [new BilingualText($"Example with {english}.", "Exemple.")],
        };

    public static async Task<Item> AddItemAsync(
        TestDatabaseFixture database,
        Guid themeId,
        string english,
        CancellationToken ct,
        ContentStatus status = ContentStatus.Validated)
    {
        await using EnglishBridgeDataContext context = database.CreateContext(TestActor.Owner);
        var item = NewItem(themeId, english, status: status);
        context.Items.Add(item);
        await context.SaveChangesAsync(ct);
        return item;
    }

    public static async Task<Lesson> AddLessonAsync(
        TestDatabaseFixture database,
        Guid themeId,
        CefrLevel level,
        CancellationToken ct,
        ContentStatus status = ContentStatus.Validated)
    {
        await using EnglishBridgeDataContext context = database.CreateContext(TestActor.Owner);
        var lesson = new Lesson
        {
            ThemeId = themeId,
            Level = level,
            Title = UniqueName("Lesson"),
            SummaryEn = "Summary.",
            SummaryFr = "Résumé.",
            ExplanationEn = "Explanation.",
            ExplanationFr = "Explication.",
            Status = status,
            Source = ContentSource.Manual,
        };
        context.Lessons.Add(lesson);
        await context.SaveChangesAsync(ct);
        return lesson;
    }
}
