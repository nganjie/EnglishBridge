using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class ExercisesControllerTests(TestDatabaseFixture database) : IDisposable
{
    private static readonly string[] OneWord = ["one"];

    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static async Task<JsonElement> DataAsync(HttpResponseMessage response, CancellationToken ct)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.GetProperty("data").Clone();
    }

    private static object Exercise(Guid themeId, string prompt) => new
    {
        theme_id = themeId,
        level = "a1",
        type = "multiple_choice",
        prompt,
        choices = new[] { "aunt", "uncle", "cousin" },
        answers = new[] { "aunt" },
    };

    [Fact]
    public async Task AiCreates_PendingReview_AdminListsAndUpdates()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var ai = factory.CreateAiClient();
        using var admin = await factory.CreateAdminClientAsync();

        using var created = await ai.PostAsJsonAsync("/api/ai/exercises", Exercise(theme.Id, "My mother's sister is my ___."), ct);
        var exercise = await DataAsync(created, ct);
        using var aiList = await ai.GetAsync($"/api/ai/exercises?theme_id={theme.Id}", ct);
        using var pending = await admin.GetAsync($"/api/admin/exercises?theme_id={theme.Id}&status=pending_review", ct);
        using var invalid = await admin.PostAsJsonAsync("/api/admin/exercises", new { theme_id = theme.Id, level = "a1", type = "reorder", prompt = "x", answers = OneWord }, ct);

        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        exercise.GetProperty("status").GetString().ShouldBe("pending_review");
        exercise.GetProperty("source").GetString().ShouldBe("ai");
        (await DataAsync(aiList, ct)).GetArrayLength().ShouldBe(1);
        (await DataAsync(pending, ct)).GetArrayLength().ShouldBe(1);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    public void Dispose() => factory.Dispose();
}
