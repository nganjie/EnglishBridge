using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class AiAuthorizationTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static object Lesson(Guid themeId) => new
    {
        theme_id = themeId,
        level = "a1",
        title = "Possessive adjectives",
        summary_en = "Use my, your, his before a noun.",
        summary_fr = "My, your, his se placent devant le nom.",
        explanation_en = "The possessive agrees with the owner.",
        explanation_fr = "Le possessif s'accorde avec le possesseur.",
        examples = new[] { new { english = "Her brother is tall.", french = "Son frère est grand." } },
        pitfalls = Array.Empty<object>(),
    };

    private static async Task<JsonElement> DataAsync(HttpResponseMessage response, CancellationToken ct)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.GetProperty("data").Clone();
    }

    private static async Task<string?> ErrorCodeAsync(HttpResponseMessage response, CancellationToken ct)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.GetProperty("error_code").GetString();
    }

    [Fact]
    public async Task AiToken_CreatesContentAsAi_PendingReview()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var client = factory.CreateAiClient();

        using var response = await client.PostAsJsonAsync("/api/ai/lessons", Lesson(theme.Id), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var data = await DataAsync(response, ct);
        data.GetProperty("status").GetString().ShouldBe("pending_review");
        data.GetProperty("source").GetString().ShouldBe("ai");
    }

    [Fact]
    public async Task WrongToken_Returns401_AndChangesNothing()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var client = factory.CreateAiClient("not-the-token");

        using var response = await client.PostAsJsonAsync("/api/admin/lessons", Lesson(theme.Id), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ErrorCodeAsync(response, ct)).ShouldBe("auth.invalid_token");
        await using var context = database.CreateContext(TestActor.Admin);
        context.Lessons.Count(l => l.ThemeId == theme.Id).ShouldBe(0);
    }

    [Fact]
    public async Task Admin_CreatesValidatedManualContent()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var client = await factory.CreateAdminClientAsync();

        using var response = await client.PostAsJsonAsync("/api/admin/lessons", Lesson(theme.Id), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await DataAsync(response, ct)).GetProperty("status").GetString().ShouldBe("validated");
    }

    [Theory]
    [InlineData("/api/admin/domains")]
    [InlineData("/api/admin/items")]
    [InlineData("/api/admin/audit-log")]
    [InlineData("/api/admin/exercises")]
    public async Task Ai_OnAdminRoutes_Returns403(string url)
    {
        using var client = factory.CreateAiClient();

        using var response = await client.GetAsync(url, ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ErrorCodeAsync(response, ct)).ShouldBe("auth.forbidden");
    }

    [Fact]
    public async Task Admin_OnAiRoutes_Returns403()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var client = await factory.CreateAdminClientAsync();

        using var response = await client.PostAsJsonAsync("/api/ai/lessons", Lesson(theme.Id), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task WithoutConfiguredToken_NoCallIsAi()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var noTokenFactory = new ApiFactory(database, withAiToken: false);
        using var client = noTokenFactory.CreateAiClient();

        using var response = await client.PostAsJsonAsync("/api/ai/lessons", Lesson(theme.Id), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AiUpdate_PutsValidatedItemBackToPendingReview()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "spoon", ct);
        using var client = factory.CreateAiClient();

        using var response = await client.PutAsJsonAsync($"/api/ai/items/{item.Id}", new
        {
            theme_id = theme.Id,
            level = "a1",
            type = "word",
            english = "spoon",
            french = "cuillère (corrigé)",
            examples = new[] { new { english = "A spoon.", french = "Une cuillère." } },
            version = item.Version,
        }, ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var data = await DataAsync(response, ct);
        data.GetProperty("status").GetString().ShouldBe("pending_review");
        data.GetProperty("source").GetString().ShouldBe("manual");
    }

    [Fact]
    public async Task AdminUpdate_KeepsPendingReviewStatus()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "fork", ct, ContentStatus.PendingReview);
        using var client = await factory.CreateAdminClientAsync();

        using var response = await client.PutAsJsonAsync($"/api/admin/items/{item.Id}", new
        {
            theme_id = theme.Id,
            level = "a1",
            type = "word",
            english = "fork",
            french = "fourchette",
            examples = new[] { new { english = "A fork.", french = "Une fourchette." } },
            version = item.Version,
        }, ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await DataAsync(response, ct)).GetProperty("status").GetString().ShouldBe("pending_review");
    }

    public void Dispose() => factory.Dispose();
}
