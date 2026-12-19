using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class AiControllerTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static async Task<JsonElement> RootAsync(HttpResponseMessage response, CancellationToken ct)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.Clone();
    }

    private static object Item(string english) => new
    {
        type = "word",
        english,
        french = "traduction",
        phonetic = "/x/",
        examples = new[] { new { english = $"I see the {english}.", french = "Je vois." } },
    };

    [Fact]
    public async Task AddItems_ThenInvisibleToLearner_UntilValidated()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var ai = factory.CreateAiClient();
        using var owner = await factory.CreateAdminClientAsync();

        using var added = await ai.PostAsJsonAsync($"/api/ai/themes/{theme.Id}/items", new { level = "a1", items = new[] { Item("lion"), Item("Lion") } }, ct);

        added.StatusCode.ShouldBe(HttpStatusCode.OK);
        var report = (await RootAsync(added, ct)).GetProperty("data");
        report.GetProperty("created").GetInt32().ShouldBe(1);
        report.GetProperty("duplicates").GetInt32().ShouldBe(1);
        report.GetProperty("results")[1].GetProperty("outcome").GetString().ShouldBe("duplicate");

        using var learner = await owner.GetAsync($"/api/themes/{theme.Id}/items", ct);
        (await RootAsync(learner, ct)).GetProperty("data").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task AddedByAi_ThenValidatedByOwner_BecomesVisibleToLearner()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var ai = factory.CreateAiClient();
        using var owner = await factory.CreateAdminClientAsync();
        using var added = await ai.PostAsJsonAsync($"/api/ai/themes/{theme.Id}/items", new { level = "a1", items = new[] { Item("tiger") } }, ct);
        var item = (await RootAsync(added, ct)).GetProperty("data").GetProperty("results")[0].GetProperty("item");

        using var queue = await owner.GetAsync($"/api/admin/review?status=pending_review&kind=item&theme_id={theme.Id}", ct);
        using var forbidden = await ai.PostAsJsonAsync("/api/admin/review/validate", new { items = new[] { new { id = item.GetProperty("id").GetGuid(), version = item.GetProperty("version").GetUInt32() } } }, ct);
        using var validated = await owner.PostAsJsonAsync("/api/admin/review/validate", new { items = new[] { new { id = item.GetProperty("id").GetGuid(), version = item.GetProperty("version").GetUInt32() } } }, ct);
        using var learner = await owner.GetAsync($"/api/themes/{theme.Id}/items", ct);

        (await RootAsync(queue, ct)).GetProperty("data").GetProperty("data")[0].GetProperty("kind").GetString().ShouldBe("item");
        forbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await RootAsync(validated, ct)).GetProperty("data").GetProperty("succeeded").GetInt32().ShouldBe(1);
        (await RootAsync(learner, ct)).GetProperty("data")[0].GetProperty("english").GetString().ShouldBe("tiger");
    }

    [Fact]
    public async Task Search_FindsAcrossThemes_WithStatus()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var word = $"zebra{Guid.NewGuid():N}";
        await ContentSamples.AddItemAsync(database, theme.Id, word, ct);
        using var ai = factory.CreateAiClient();

        using var response = await ai.GetAsync($"/api/ai/items/search?q={word.ToUpperInvariant()}", ct);

        var data = (await RootAsync(response, ct)).GetProperty("data");
        data.GetProperty("data")[0].GetProperty("status").GetString().ShouldBe("validated");
        data.GetProperty("meta").GetProperty("limit").GetInt32().ShouldBe(20);
    }

    [Fact]
    public async Task Catalog_AndThemeContent_AreReadable()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct, active: false);
        await ContentSamples.AddItemAsync(database, theme.Id, "owl", ct);
        using var ai = factory.CreateAiClient();

        using var catalog = await ai.GetAsync("/api/ai/catalog", ct);
        using var content = await ai.GetAsync($"/api/ai/themes/{theme.Id}/content?level=a1", ct);

        catalog.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await catalog.Content.ReadAsStringAsync(ct)).ShouldContain(theme.Id.ToString());
        var data = (await RootAsync(content, ct)).GetProperty("data");
        data.GetProperty("items")[0].GetProperty("english").GetString().ShouldBe("owl");
    }

    [Fact]
    public async Task Ai_CanCreateActivateAndDeleteTheme()
    {
        var existing = await ContentSamples.CreateThemeAsync(database, ct);
        using var ai = factory.CreateAiClient();

        using var created = await ai.PostAsJsonAsync("/api/ai/themes", new { domain_id = existing.DomainId, name = ContentSamples.UniqueName("Thème IA") }, ct);
        var theme = (await RootAsync(created, ct)).GetProperty("data");
        var id = theme.GetProperty("id").GetGuid();
        using var updated = await ai.PutAsJsonAsync($"/api/ai/themes/{id}", new
        {
            domain_id = existing.DomainId,
            name = theme.GetProperty("name").GetString(),
            is_active = false,
            version = theme.GetProperty("version").GetUInt32(),
        }, ct);
        using var deleted = await ai.DeleteAsync($"/api/ai/themes/{id}", ct);

        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        updated.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await RootAsync(updated, ct)).GetProperty("data").GetProperty("is_active").GetBoolean().ShouldBeFalse();
        deleted.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Ai_CanDeleteValidatedItem_AndItIsJournaledAsAi()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "bear", ct);
        using var ai = factory.CreateAiClient();

        using var response = await ai.DeleteAsync($"/api/ai/items/{item.Id}", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        await using var context = database.CreateContext(TestActor.Admin);
        context.AuditLog.Where(e => e.EntityId == item.Id).OrderByDescending(e => e.OccurredAt).First()
            .ActorType.ShouldBe(EnglishBridge.Models.Content.ActorType.Ai);
    }

    [Fact]
    public async Task Import_DryRun_IsAvailableToAi()
    {
        using var ai = factory.CreateAiClient();

        using var response = await ai.PostAsJsonAsync("/api/ai/import?dry_run=true", new { domains = Array.Empty<object>() }, ct);

        response.StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task ValidateAll_IsReservedToTheOwner_AndFollowsTheFilters()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "validate-all", ct, EnglishBridge.Models.Content.ContentStatus.PendingReview);
        using var ai = factory.CreateAiClient();
        using var owner = await factory.CreateAdminClientAsync();

        using var forbidden = await ai.PostAsync($"/api/admin/review/validate-all?theme_id={theme.Id}", null, ct);
        using var validated = await owner.PostAsync($"/api/admin/review/validate-all?theme_id={theme.Id}&level=a1", null, ct);
        using var learner = await owner.GetAsync($"/api/themes/{theme.Id}/items", ct);

        forbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await RootAsync(validated, ct)).GetProperty("data").GetProperty("total").GetInt32().ShouldBe(1);
        (await RootAsync(learner, ct)).GetProperty("data")[0].GetProperty("english").GetString().ShouldBe("validate-all");
    }
}
