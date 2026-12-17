using System.Security.Cryptography;
using EnglishBridge.Mcp.Services;
using EnglishBridge.Mcp.Services.Interfaces;
using EnglishBridge.Mcp.Tools;
using EnglishBridge.Tests.Fixtures;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;

namespace EnglishBridge.Tests.Mcp;

/// <summary>
/// Serveur MCP complet en mémoire, dont les appels à l'API arrivent sur <see cref="ApiFactory"/>
/// (base temporaire) : client MCP → serveur MCP → API → PostgreSQL.
/// </summary>
public sealed class McpFactory(ApiFactory api, string? accessToken = null) : WebApplicationFactory<CatalogTools>
{
    public static readonly string AccessToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public async Task<McpClient> ConnectAsync(CancellationToken ct, string? token = null)
    {
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri(Server.BaseAddress, "mcp"),
                TransportMode = HttpTransportMode.StreamableHttp,
                AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token ?? AccessToken}" },
            },
            CreateClient(),
            ownsHttpClient: true);

        return await McpClient.CreateAsync(transport, cancellationToken: ct);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Mcp:AccessToken", accessToken ?? AccessToken);
        builder.UseSetting("Api:BaseUrl", "http://localhost/");
        builder.UseSetting("Api:Token", ApiFactory.AiToken);
        builder.ConfigureTestServices(services => services
            .AddHttpClient<IEnglishBridgeApiClient, EnglishBridgeApiClient>()
            .ConfigurePrimaryHttpMessageHandler(() => api.Server.CreateHandler()));
    }
}
