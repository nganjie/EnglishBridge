using Microsoft.Extensions.Hosting;

// Squelette du serveur MCP. Les outils (Tools/) et le client HTTP de l'API (Services/)
// arrivent avec la fonctionnalité « serveur-mcp » : ce projet ne référence que Models
// et n'accède jamais à la base de données.
var builder = Host.CreateApplicationBuilder(args);

using var host = builder.Build();
await host.RunAsync();
