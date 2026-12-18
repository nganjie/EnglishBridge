using System.Net;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

/// <summary>L'API sert le frontend compilé et règle la mise en cache de ses fichiers.</summary>
[Collection(DatabaseTestGroup.Name)]
public sealed class FrontendHostingTests(TestDatabaseFixture database) : IDisposable
{
    private readonly FrontendHost host = new(database);

    [Fact]
    public async Task HashedFile_IsServedWithLongCache()
    {
        using var response = await GetAsync("/main-ABCD1234.js");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain("console.log");
        response.Headers.CacheControl!.ToString().ShouldBe("public, max-age=31536000, immutable");
    }

    [Fact]
    public async Task HashedMedia_IsServedWithLongCache()
    {
        using var response = await GetAsync("/media/font-ABCD1234.woff2");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().ShouldBe("public, max-age=31536000, immutable");
    }

    [Fact]
    public async Task UnhashedFile_IsServedWithShortCache()
    {
        using var response = await GetAsync("/favicon.ico");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().ShouldBe("public, max-age=86400");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    [InlineData("/progression")]
    [InlineData("/themes/12?level=a2")]
    public async Task AppRoutes_ServeIndexWithoutCache(string path)
    {
        using var response = await GetAsync(path);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe(FrontendHost.IndexHtml);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/html");
        response.Headers.CacheControl!.NoCache.ShouldBeTrue();
    }

    [Fact]
    public async Task MissingFile_Returns404()
    {
        using var response = await GetAsync("/missing-ABCD1234.js");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("/api")]
    [InlineData("/api/unknown")]
    [InlineData("/api/unknown/deeper")]
    public async Task UnknownApiRoute_ReturnsJson404(string path)
    {
        using var response = await GetAsync(path);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        json.RootElement.GetProperty("success").GetBoolean().ShouldBeFalse();
        json.RootElement.GetProperty("error_code").GetString().ShouldBe("server.not_found");
    }

    [Fact]
    public async Task KnownApiRoute_StillAnswers()
    {
        using var response = await GetAsync("/api/health");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/json");
    }

    public void Dispose() => host.Dispose();

    private async Task<HttpResponseMessage> GetAsync(string path)
    {
        using var client = host.Factory.CreateClient();
        return await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);
    }
}
