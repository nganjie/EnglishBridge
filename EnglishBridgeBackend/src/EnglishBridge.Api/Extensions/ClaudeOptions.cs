namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Accès à l'API Anthropic pour la correction des rédactions (spec dictee-ecriture) et les conversations (spec conversations-ia).
/// La clé vient de la variable d'environnement <c>Claude__ApiKey</c>, jamais du dépôt ; sans elle, ni correction ni conversation.
/// </summary>
public sealed class ClaudeOptions
{
    public const string SectionName = "Claude";

    public string? ApiKey { get; set; }

    public string Model { get; set; } = "claude-opus-5-5";

    /// <summary>Corrections permises par apprenant et par jour.</summary>
    public int DailyCorrections { get; set; } = 10;

    /// <summary>Répliques de conversation permises par apprenant et par jour (spec conversations-ia, CI7).</summary>
    public int DailyConversationMessages { get; set; } = 60;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
