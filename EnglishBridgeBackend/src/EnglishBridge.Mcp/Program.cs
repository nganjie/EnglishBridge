namespace EnglishBridge.Mcp;

/// <summary>Point d'entrée du serveur MCP (classe nommée : le projet de tests référence aussi l'API).</summary>
public static class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        await using var app = builder.Build();
        await app.RunAsync();
    }
}
