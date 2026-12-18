using System.Net;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

/// <summary>
/// Le site est servi par son propre conteneur : l'API ne sert aucun fichier, répond en JSON à une
/// route <c>/api</c> inconnue et autorise l'origine du site (sans cookies : la session est le jeton JWT).
/// </summary>
[Collection(DatabaseTestGroup.Name)]
public sealed class ApiFallbackTests(TestDatabaseFixture database) : IDisposable
{
    private const string AppOrigin = "https://app.example.test";

    private readonly ProxyHost host = new(database, corsOrigin: AppOrigin);

    [Theory]
    [InlineData("/api")]
    [InlineData("/api/unknown")]
    [InlineData("/api/unknown/deeper")]
    public async Task UnknownApiRoute_ReturnsJson404(string path)
    {
        using var response = await SendAsync(HttpMethod.Get, path);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        json.RootElement.GetProperty("success").GetBoolean().ShouldBeFalse();
        json.RootElement.GetProperty("error_code").GetString().ShouldBe("server.not_found");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    [InlineData("/progression")]
    public async Task SiteFiles_AreNotServed(string path)
    {
        using var response = await SendAsync(HttpMethod.Get, path);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Preflight_FromApplication_AllowsTheBearerHeader_WithoutCookies()
    {
        using var response = await SendAsync(HttpMethod.Options, "/api/account/refresh", AppOrigin, preflight: true);

        response.Headers.GetValues("Access-Control-Allow-Origin").ShouldBe([AppOrigin]);
        response.Headers.GetValues("Access-Control-Allow-Headers").Single().ShouldContain("authorization", Case.Insensitive);
        response.Headers.Contains("Access-Control-Allow-Credentials").ShouldBeFalse();
    }

    [Fact]
    public async Task Request_FromOtherOrigin_IsNotAllowed()
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/health", "https://other.example.test");

        response.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
    }

    public void Dispose() => host.Dispose();

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? origin = null, bool preflight = false)
    {
        using var client = host.Factory.CreateClient();
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        if (preflight)
        {
            request.Headers.Add("Access-Control-Request-Method", "POST");
            request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
