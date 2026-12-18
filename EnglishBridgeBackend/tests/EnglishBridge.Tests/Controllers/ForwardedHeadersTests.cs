using System.Net.Http.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

/// <summary>
/// Derrière Nginx, l'API lit l'adresse du visiteur dans <c>X-Forwarded-For</c>, mais seulement
/// si l'appel vient d'un proxy de confiance (boucle locale et réseaux privés par défaut).
/// </summary>
[Collection(DatabaseTestGroup.Name)]
public sealed class ForwardedHeadersTests(TestDatabaseFixture database)
{
    private const string Visitor = "198.51.100.7";

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("172.18.0.1")]
    [InlineData("10.0.0.5")]
    public async Task FromTrustedProxy_UsesForwardedAddressAndScheme(string proxy)
    {
        using var host = new FrontendHost(database);

        var seen = await GetRemoteAsync(host, proxy);

        seen.Address.ShouldBe(Visitor);
        seen.Scheme.ShouldBe("https");
    }

    [Fact]
    public async Task FromUnknownAddress_IgnoresForwardedHeaders()
    {
        using var host = new FrontendHost(database);

        var seen = await GetRemoteAsync(host, "203.0.113.9");

        seen.Address.ShouldBe("203.0.113.9");
        seen.Scheme.ShouldBe("http");
    }

    [Fact]
    public async Task ConfiguredNetworks_ReplaceDefaults()
    {
        using var host = new FrontendHost(database, knownNetworks: "203.0.113.0/24");

        (await GetRemoteAsync(host, "203.0.113.9")).Address.ShouldBe(Visitor);
        (await GetRemoteAsync(host, "172.18.0.1")).Address.ShouldBe("172.18.0.1");
    }

    private static async Task<RemoteSeen> GetRemoteAsync(FrontendHost host, string from)
    {
        using var client = host.Factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/test/remote", UriKind.Relative));
        request.Headers.Add(FrontendHost.RemoteHeader, from);
        request.Headers.Add("X-Forwarded-For", Visitor);
        request.Headers.Add("X-Forwarded-Proto", "https");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RemoteSeen>(TestContext.Current.CancellationToken))!;
    }

    private sealed record RemoteSeen(string Address, string Scheme);
}
