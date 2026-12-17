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
    public const string InvalidRefreshToken = "account.invalid_refresh_token";
}
