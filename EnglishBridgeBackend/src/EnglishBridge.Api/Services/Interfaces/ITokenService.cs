using EnglishBridge.Entities.Data;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Jetons d'accès JWT et jetons de renouvellement à usage unique (spec comptes, C1 et C7).</summary>
public interface ITokenService
{
    /// <summary>Jeton d'accès signé : identifiant, e-mail, nom, rôles et tampon de sécurité.</summary>
    AccessToken CreateAccessToken(User user, IReadOnlyCollection<string> roles);

    /// <summary>Nouveau jeton de renouvellement ; <paramref name="familyId"/> absent = nouvelle lignée (connexion).</summary>
    Task<IssuedRefreshToken> IssueRefreshTokenAsync(Guid userId, bool persistent, Guid? familyId, CancellationToken ct);

    /// <summary>
    /// Consomme le jeton et en délivre un nouveau dans la même lignée. Un jeton inconnu, expiré ou révoqué
    /// est refusé ; un jeton déjà consommé (rejoué) révoque toute sa lignée.
    /// </summary>
    Task<RotationResult> RotateAsync(string refreshToken, CancellationToken ct);

    /// <summary>Révoque la lignée du jeton (déconnexion). Sans effet sur un jeton inconnu.</summary>
    Task RevokeFamilyAsync(string refreshToken, CancellationToken ct);

    /// <summary>Révoque tous les jetons de renouvellement d'un utilisateur.</summary>
    Task RevokeAllAsync(Guid userId, CancellationToken ct);

    /// <summary>Vrai si ce jeton de renouvellement existe et a été émis avec « Rester connecté ».</summary>
    Task<bool> IsPersistentAsync(string? refreshToken, CancellationToken ct);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

public sealed record IssuedRefreshToken(string Token, DateTimeOffset ExpiresAt, bool Persistent);

/// <summary>Résultat d'un renouvellement : <see cref="UserId"/> et <see cref="Token"/> sont absents en cas de refus.</summary>
public sealed record RotationResult(Guid? UserId, IssuedRefreshToken? Token)
{
    public bool Succeeded => UserId is not null;

    public static RotationResult Refused { get; } = new(null, null);
}
