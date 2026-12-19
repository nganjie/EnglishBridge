namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Accès à l'API Anthropic pour la correction des rédactions (spec dictee-ecriture, DE6, DE9, DE10).
/// La clé vient de la variable d'environnement <c>Claude__ApiKey</c>, jamais du dépôt ; sans elle, pas de correction.
/// </summary>
public sealed class ClaudeOptions
{
    public const string SectionName = "Claude";

    public string? ApiKey { get; set; }

    public string Model { get; set; } = "claude-opus-5-5";

    /// <summary>Corrections permises par apprenant et par jour.</summary>
    public int DailyCorrections { get; set; } = 10;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
