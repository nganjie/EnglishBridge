using System.Net;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class HealthControllerTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);

    [Fact]
    public async Task Get_WithDatabase_Returns200InSnakeCase()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        json.RootElement.GetProperty("success").GetBoolean().ShouldBeTrue();
        json.RootElement.GetProperty("data").GetProperty("status").GetString().ShouldBe("healthy");
        json.RootElement.GetProperty("data").GetProperty("database").GetBoolean().ShouldBeTrue();
    }

    public void Dispose() => factory.Dispose();
}
