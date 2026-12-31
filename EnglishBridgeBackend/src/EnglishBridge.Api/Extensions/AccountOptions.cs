namespace EnglishBridge.Api.Extensions;

/// <summary>Comptes (section « Accounts »). Les e-mails des administrateurs viennent des secrets ou de l'environnement.</summary>
public sealed class AccountOptions
{
    public const string SectionName = "Accounts";

    /// <summary>Comptes qui reçoivent le rôle Admin à l'inscription ou au démarrage (spec comptes, C4).</summary>
    public string[] AdminEmails { get; set; } = [];

    /// <summary>Tentatives de connexion et d'inscription admises par minute et par adresse IP (spec comptes, C6).</summary>
    public int AuthAttemptsPerMinute { get; set; } = 10;

    /// <summary>Adresse du site, pour les liens envoyés par e-mail (spec mot-de-passe-oublie).</summary>
    public string AppUrl { get; set; } = "http://localhost:4200";
}
