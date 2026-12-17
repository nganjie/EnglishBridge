using EnglishBridge.Mcp.Extensions;

namespace EnglishBridge.Mcp;

/// <summary>
/// Serveur MCP d'EnglishBridge. Par défaut en HTTP « streamable » sur <c>/mcp</c> (jeton d'accès obligatoire) ;
/// avec <c>--stdio</c>, pour un client de bureau qui lance lui-même le processus. Classe nommée : le projet de
/// tests référence aussi l'API, dont le <c>Program</c> est de premier niveau.
/// </summary>
public static class Program
{
    public const string StdioFlag = "--stdio";

    public static async Task Main(string[] args)
    {
        if (args.Contains(StdioFlag))
        {
            await RunStdioAsync(args.Where(a => a != StdioFlag).ToArray());
            return;
        }

        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddOptions<McpAccessOptions>().Bind(builder.Configuration.GetSection(McpAccessOptions.SectionName));
        builder.Services.AddEnglishBridgeMcp(builder.Configuration).WithHttpTransport();

        await using var app = builder.Build();
        app.UseEnglishBridgeMcp();
        await app.RunAsync();
    }

    private static async Task RunStdioAsync(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // stdout porte le protocole : tous les journaux vont sur stderr.
        builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);
        builder.Services.AddEnglishBridgeMcp(builder.Configuration).WithStdioServerTransport();

        using var host = builder.Build();
        await host.RunAsync();
    }
}
