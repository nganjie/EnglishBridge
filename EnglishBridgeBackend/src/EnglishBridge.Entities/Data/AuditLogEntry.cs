using EnglishBridge.Models.Content;

namespace EnglishBridge.Entities.Data;

/// <summary>Une écriture d'une entité de contenu. Jamais modifiée ni supprimée.</summary>
public sealed class AuditLogEntry : EntityBase
{
    public DateTimeOffset OccurredAt { get; init; }

    public ActorType ActorType { get; init; }

    public Guid? ActorId { get; init; }

    public required string EntityType { get; init; }

    public Guid EntityId { get; init; }

    public AuditAction Action { get; init; }

    /// <summary>Valeurs avant l'écriture (JSON, colonne jsonb) ; absent pour une création.</summary>
    public string? Before { get; init; }

    /// <summary>Valeurs après l'écriture (JSON, colonne jsonb) ; absent pour une suppression.</summary>
    public string? After { get; init; }
}
