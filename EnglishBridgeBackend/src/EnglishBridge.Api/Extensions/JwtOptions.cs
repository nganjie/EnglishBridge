namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Jetons des comptes (section « Jwt »). La clé de signature vient des secrets ou de l'environnement,
/// jamais du dépôt ; elle doit faire au moins 32 octets.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string SigningKey { get; set; } = string.Empty;

    public string Issuer { get; set; } = "EnglishBridge";

    public string Audience { get; set; } = "EnglishBridge";

    /// <summary>Durée du jeton d'accès (spec comptes, C7 : 2 jours).</summary>
    public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromDays(2);
}
