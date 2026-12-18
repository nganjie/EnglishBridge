using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class LevelsControllerTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Overview_Placement_AndLevelTest_ThroughTheApi()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        foreach (var word in new[] { "one", "two", "three", "four" })
        {
            await ContentSamples.AddItemAsync(database, theme.Id, $"{word} {Guid.NewGuid():N}", ct);
        }

        using var client = await factory.CreateLearnerClientAsync();

        var overview = await ReadAsync(await client.GetAsync("/api/tests/overview", ct));
        overview.GetProperty("starting_level").GetString().ShouldBe("a1");
        overview.GetProperty("placement").GetProperty("status").GetString().ShouldBe("none");
        overview.GetProperty("levels").GetArrayLength().ShouldBe(6);
        overview.GetProperty("levels")[0].GetProperty("available").GetBoolean().ShouldBeFalse();

        var placement = await ReadAsync(await client.PostAsJsonAsync("/api/placement", new { restart = false }, ct));
        placement.GetProperty("status").GetString().ShouldBe("in_progress");
        var attemptId = placement.GetProperty("attempt_id").GetGuid();
        var attempt = await ReadAsync(await client.GetAsync($"/api/tests/{attemptId}", ct));
        (attempt.GetProperty("kind").GetString(), attempt.GetProperty("level").GetString()).ShouldBe(("placement", "a1"));
        (await ReadAsync(await client.GetAsync("/api/placement", ct))).GetProperty("attempt_id").GetGuid().ShouldBe(attemptId);

        var finished = await ReadAsync(await client.PostAsync($"/api/tests/{attemptId}/finish", null, ct));
        finished.GetProperty("passed").GetBoolean().ShouldBeFalse();
        var done = await ReadAsync(await client.GetAsync("/api/placement", ct));
        (done.GetProperty("status").GetString(), done.GetProperty("result").GetString()).ShouldBe(("done", "a1"));

        using var closed = await client.PostAsync("/api/levels/a1/test", null, ct);
        closed.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var unknown = await client.PostAsync("/api/levels/z9/test", null, ct);
        unknown.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Routes_RequireALearner()
    {
        using var anonymous = factory.CreateClient();
        (await anonymous.GetAsync("/api/tests/overview", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.PostAsync("/api/placement", null, ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var ai = factory.CreateAiClient();
        (await ai.GetAsync("/api/placement", ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ai.PostAsync("/api/levels/a1/test", null, ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    public void Dispose() => factory.Dispose();

    private async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            response.IsSuccessStatusCode.ShouldBeTrue(body);
            return JsonDocument.Parse(body).RootElement.GetProperty("data").Clone();
        }
    }
}
