namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Clés VAPID des notifications Web Push (spec rappels, N9). Fournies par variables d'environnement
/// (<c>Push__PublicKey</c>, <c>Push__PrivateKey</c>, <c>Push__Subject</c>), jamais dans le dépôt ; sans elles, pas de rappel.
/// </summary>
public sealed class PushOptions
{
    public const string SectionName = "Push";

    public string? PublicKey { get; set; }

    public string? PrivateKey { get; set; }

    /// <summary>Contact donné aux services push : <c>mailto:</c> ou adresse du site.</summary>
    public string? Subject { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(PublicKey) && !string.IsNullOrWhiteSpace(PrivateKey) && !string.IsNullOrWhiteSpace(Subject);
}
