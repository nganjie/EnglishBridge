namespace EnglishBridge.Entities.Data;

/// <summary>
/// Jeton de renouvellement, à usage unique. Seule son empreinte SHA-256 est stockée.
/// Tous les jetons issus d'une même connexion partagent une lignée (<see cref="FamilyId"/>) :
/// rejouer un jeton déjà consommé révoque toute la lignée.
/// </summary>
public sealed class RefreshToken : EntityBase
{
    public Guid UserId { get; init; }

    public required string TokenHash { get; init; }

    public Guid FamilyId { get; init; }

    /// <summary>Vrai si « Rester connecté » : le cookie survit à la fermeture du navigateur.</summary>
    public bool Persistent { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }

    public DateTimeOffset? ConsumedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }
}
