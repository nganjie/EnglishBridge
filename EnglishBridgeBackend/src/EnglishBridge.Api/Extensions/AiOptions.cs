namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Jeton partagé avec le serveur MCP (section « Ai ») : un appel qui le présente est celui de l'IA.
/// Lu depuis les secrets ou l'environnement, jamais depuis le dépôt.
/// </summary>
public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public string? Token { get; set; }
}
