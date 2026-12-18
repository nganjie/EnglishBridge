using System.Net;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class ProgressControllerTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    public static TheoryData<string> Routes =>
    [
        "/api/progress/dashboard?tz=Europe/Paris",
        "/api/progress/summary?tz=Europe/Paris",
        "/api/progress/domains",
        "/api/progress/weak-items",
        "/api/tests/history?offset=0&limit=5",
    ];

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Routes_AreForLearnersOnly(string url)
    {
        using var anonymous = factory.CreateClient();
        using var ai = factory.CreateAiClient();
        using var learner = await factory.CreateLearnerClientAsync();

        (await anonymous.GetAsync(url, ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ai.GetAsync(url, ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var response = await learner.GetAsync(url, ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        json.RootElement.GetProperty("success").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Dashboard_UsesSnakeCaseAndLowercaseEnums()
    {
        using var learner = await factory.CreateLearnerClientAsync();

        using var json = JsonDocument.Parse(await (await learner.GetAsync("/api/progress/dashboard", ct)).Content.ReadAsStringAsync(ct));

        var data = json.RootElement.GetProperty("data");
        data.GetProperty("current_streak").GetInt32().ShouldBe(0);
        data.GetProperty("standing").GetProperty("current_level").GetString().ShouldBe("a1");
        data.GetProperty("standing").GetProperty("levels")[0].GetProperty("status").GetString().ShouldNotBeNull();
        data.GetProperty("cards_per_day").GetArrayLength().ShouldBe(30);
    }

    public void Dispose() => factory.Dispose();
}
