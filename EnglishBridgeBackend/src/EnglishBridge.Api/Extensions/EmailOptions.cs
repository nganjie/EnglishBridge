namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Serveur SMTP des e-mails (spec mot-de-passe-oublie, MO4). Fourni par variables d'environnement
/// (<c>Email__Host</c>, <c>Email__Port</c>, <c>Email__Username</c>, <c>Email__Password</c>, <c>Email__From</c>),
/// jamais dans le dépôt ; sans hôte ni expéditeur, aucun e-mail n'est envoyé.
/// </summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string? Host { get; set; }

    /// <summary>587 (STARTTLS) par défaut ; 465 pour une connexion chiffrée d'emblée.</summary>
    public int Port { get; set; } = 587;

    public string? Username { get; set; }

    public string? Password { get; set; }

    /// <summary>Adresse de l'expéditeur.</summary>
    public string? From { get; set; }

    public string FromName { get; set; } = "EnglishBridge";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(From);
}
