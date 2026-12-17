using System.Net;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class ErrorHandlingTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);

    [Fact]
    public async Task UnhandledException_ReturnsApiResponse500InSnakeCase()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/test/throw", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        json.RootElement.GetProperty("success").GetBoolean().ShouldBeFalse();
        json.RootElement.GetProperty("error_code").GetString().ShouldBe("server.unexpected");
    }

    [Fact]
    public async Task UnhandledException_OutsideDevelopment_HidesExceptionMessage()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/test/throw", UriKind.Relative), TestContext.Current.CancellationToken);

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.ShouldNotContain("Erreur volontaire de test.");
    }

    public void Dispose() => factory.Dispose();
}
