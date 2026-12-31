namespace EnglishBridge.Models.Accounts;

/// <summary>Codes d'erreur des comptes (spec comptes).</summary>
public static class AccountErrorCodes
{
    public const string EmailTaken = "account.email_taken";
    public const string InvalidCredentials = "account.invalid_credentials";
    public const string Locked = "account.locked";
    public const string Disabled = "account.disabled";
    public const string WeakPassword = "account.weak_password";
    public const string InvalidEmail = "account.invalid_email";
    public const string InvalidDisplayName = "account.invalid_display_name";
    public const string LastAdmin = "account.last_admin";
    public const string NotYourself = "account.not_yourself";
    public const string NotFound = "account.not_found";

    /// <summary>L'envoi d'e-mails n'est pas configuré ou a échoué (spec mot-de-passe-oublie).</summary>
    public const string EmailUnavailable = "account.email_unavailable";

    /// <summary>Lien de réinitialisation inconnu, expiré ou déjà utilisé.</summary>
    public const string InvalidResetLink = "account.invalid_reset_link";
}
