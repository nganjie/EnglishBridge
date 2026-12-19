namespace EnglishBridge.Models;

/// <summary>Codes d'erreur d'identification et d'accès.</summary>
public static class AuthErrorCodes
{
    /// <summary>Un jeton est présenté mais il n'est pas reconnu (401).</summary>
    public const string InvalidToken = "auth.invalid_token";

    /// <summary>Aucun compte connecté (401).</summary>
    public const string Unauthenticated = "auth.unauthenticated";

    /// <summary>L'acteur est reconnu mais n'a pas accès à cette route (403).</summary>
    public const string Forbidden = "auth.forbidden";

    /// <summary>Le jeton de l'IA est reconnu mais son accès est coupé depuis l'administration (403).</summary>
    public const string AiDisabled = "auth.ai_disabled";

    /// <summary>Trop de tentatives de connexion ou d'inscription depuis cette adresse (429).</summary>
    public const string TooManyRequests = "auth.too_many_requests";
}
