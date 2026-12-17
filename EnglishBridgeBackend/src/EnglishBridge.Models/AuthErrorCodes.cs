namespace EnglishBridge.Models;

/// <summary>Codes d'erreur d'identification et d'accès.</summary>
public static class AuthErrorCodes
{
    /// <summary>Un jeton est présenté mais il n'est pas reconnu (401).</summary>
    public const string InvalidToken = "auth.invalid_token";

    /// <summary>Aucun compte connecté (401).</summary>
    public const string Unauthenticated = "auth.unauthenticated";

    /// <summary>Requête qui repose sur le cookie sans l'en-tête <c>X-Requested-With</c> (400, protection CSRF).</summary>
    public const string MissingRequestedWith = "auth.missing_requested_with";

    /// <summary>L'acteur est reconnu mais n'a pas accès à cette route (403).</summary>
    public const string Forbidden = "auth.forbidden";

    /// <summary>Trop de tentatives de connexion ou d'inscription depuis cette adresse (429).</summary>
    public const string TooManyRequests = "auth.too_many_requests";
}
