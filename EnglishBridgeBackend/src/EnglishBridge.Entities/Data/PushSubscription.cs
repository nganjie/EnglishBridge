namespace EnglishBridge.Entities.Data;

/// <summary>Abonnement Web Push d'un appareil (navigateur) de l'apprenant (spec rappels, N5).</summary>
public sealed class PushSubscription : EntityBase
{
    public Guid UserId { get; set; }

    /// <summary>Adresse du service push du navigateur ; unique.</summary>
    public required string Endpoint { get; init; }

    public required string P256dh { get; set; }

    public required string Auth { get; set; }

    /// <summary>Navigateur, pour le reconnaître dans le profil.</summary>
    public string? UserAgent { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? LastSuccessAt { get; set; }
}
