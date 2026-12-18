using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class RemindersControllerTests(TestDatabaseFixture database) : IDisposable
{
    private static readonly int[] WeekStart = [1, 2];
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Settings_ThroughTheApi_WithoutPushKeys()
    {
        using var client = await factory.CreateLearnerClientAsync();

        var settings = await ReadAsync(await client.GetAsync("/api/reminders", ct));
        settings.GetProperty("available").GetBoolean().ShouldBeFalse();
        settings.GetProperty("time").GetString().ShouldBe("19:00");

        var saved = await ReadAsync(await client.PutAsJsonAsync(
            "/api/reminders",
            new { enabled = true, time = "08:30", days = WeekStart, time_zone = "Europe/Paris", weekly_report = true },
            ct));
        (saved.GetProperty("enabled").GetBoolean(), saved.GetProperty("time").GetString()).ShouldBe((true, "08:30"));

        using var invalid = await client.PutAsJsonAsync("/api/reminders", new { enabled = true, time = "8h" }, ct);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var unavailable = await client.PostAsync("/api/reminders/test", null, ct);
        unavailable.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var removed = await client.DeleteAsync("/api/reminders/subscriptions?endpoint=https%3A%2F%2Fpush.example.com%2Fx", ct);
        removed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Routes_RequireALearner()
    {
        using var anonymous = factory.CreateClient();
        (await anonymous.GetAsync("/api/reminders", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var ai = factory.CreateAiClient();
        (await ai.PostAsync("/api/reminders/test", null, ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    public void Dispose() => factory.Dispose();

    private async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(ct));
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            return json.RootElement.GetProperty("data").Clone();
        }
    }
}
