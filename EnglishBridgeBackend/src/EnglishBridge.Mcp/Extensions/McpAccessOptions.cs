namespace EnglishBridge.Mcp.Extensions;

/// <summary>
/// Jeton d'accès que tout client IA doit présenter au serveur MCP en HTTP (section « Mcp »).
/// Lu depuis les secrets ou l'environnement, jamais depuis le dépôt.
/// </summary>
public sealed class McpAccessOptions
{
    public const string SectionName = "Mcp";

    public string? AccessToken { get; set; }
}
