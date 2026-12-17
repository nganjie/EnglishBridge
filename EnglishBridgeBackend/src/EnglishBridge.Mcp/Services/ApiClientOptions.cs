namespace EnglishBridge.Mcp.Services;

/// <summary>
/// Accès à l'API (section « Api ») : adresse et jeton partagé (<c>Api:Token</c>, égal à <c>Ai:Token</c> de l'API).
/// Le jeton vient des secrets ou de l'environnement, jamais du dépôt.
/// </summary>
public sealed class ApiClientOptions
{
    public const string SectionName = "Api";

    public Uri? BaseUrl { get; set; }

    public string? Token { get; set; }
}
