namespace EnglishBridge.Entities.Data;

/// <summary>
/// Lien de réinitialisation du mot de passe (spec mot-de-passe-oublie, MO2) : seul le hachage SHA-256 du jeton est gardé ;
/// valable une heure, à usage unique.
/// </summary>
public sealed class PasswordResetToken : EntityBase
{
    public Guid UserId { get; init; }

    /// <summary>SHA-256 du jeton envoyé par e-mail, en hexadécimal.</summary>
    public required string TokenHash { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }

    public DateTimeOffset? UsedAt { get; set; }
}
