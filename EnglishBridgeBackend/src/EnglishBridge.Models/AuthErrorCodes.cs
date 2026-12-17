namespace EnglishBridge.Models;

/// <summary>Codes d'erreur d'identification et d'accès.</summary>
public static class AuthErrorCodes
{
    /// <summary>Un jeton est présenté mais il n'est pas reconnu (401).</summary>
    public const string InvalidToken = "auth.invalid_token";

    /// <summary>L'acteur est reconnu mais n'a pas accès à cette route (403).</summary>
    public const string Forbidden = "auth.forbidden";
}
