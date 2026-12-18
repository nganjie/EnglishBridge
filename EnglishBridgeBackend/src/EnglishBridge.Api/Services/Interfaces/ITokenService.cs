using EnglishBridge.Entities.Data;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Jetons d'accès JWT : la session tout entière (specs comptes, C1, et session-jwt).</summary>
public interface ITokenService
{
    /// <summary>Jeton d'accès signé : identifiant, e-mail, nom, rôles et tampon de sécurité.</summary>
    AccessToken CreateAccessToken(User user, IReadOnlyCollection<string> roles);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);
