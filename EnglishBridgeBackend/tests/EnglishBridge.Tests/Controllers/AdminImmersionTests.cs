using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class AdminImmersionTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static async Task<JsonElement> DataAsync(HttpResponseMessage response, CancellationToken ct)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.GetProperty("data").Clone();
    }

    [Fact]
    public async Task Admin_CreatesValidatedResource_ThenUpdatesAndDeletesIt()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var admin = await factory.CreateAdminClientAsync();

        using var created = await admin.PostAsJsonAsync("/api/admin/immersion/resources", new
        {
            theme_id = theme.Id,
            level = "a2",
            kind = "reading",
            title = "A day in London",
            summary = "Une journée à Londres.",
            text = "I woke up early and took the tube.",
        }, ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var resource = await DataAsync(created, ct);
        resource.GetProperty("status").GetString().ShouldBe("validated");
        resource.GetProperty("source").GetString().ShouldBe("manual");
        var id = resource.GetProperty("id").GetGuid();

        using var updated = await admin.PutAsJsonAsync($"/api/admin/immersion/resources/{id}", new
        {
            theme_id = theme.Id,
            level = "a2",
            kind = "reading",
            title = "A day in London",
            summary = "Une journée à Londres, en métro.",
            text = "I woke up early and took the tube.",
            version = resource.GetProperty("version").GetUInt32(),
        }, ct);
        updated.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await DataAsync(updated, ct)).GetProperty("summary").GetString().ShouldBe("Une journée à Londres, en métro.");

        (await admin.DeleteAsync($"/api/admin/immersion/resources/{id}", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.GetAsync($"/api/admin/immersion/resources/{id}", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Learner_CannotCreateResource()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var learner = await factory.CreateLearnerClientAsync();

        using var response = await learner.PostAsJsonAsync("/api/admin/immersion/resources", new { theme_id = theme.Id }, ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    public void Dispose() => factory.Dispose();
}
