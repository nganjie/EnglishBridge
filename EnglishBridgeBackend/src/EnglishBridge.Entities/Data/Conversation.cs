using EnglishBridge.Models.Content;
using EnglishBridge.Models.Conversations;

namespace EnglishBridge.Entities.Data;

/// <summary>Conversation d'un apprenant avec l'IA sur une situation (spec conversations-ia).</summary>
public sealed class Conversation : EntityBase
{
    public Guid UserId { get; init; }

    public required string ScenarioId { get; init; }

    /// <summary>Niveau de l'apprenant au démarrage : l'IA s'y tient pendant toute la conversation.</summary>
    public CefrLevel Level { get; init; }

    public DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }

    public bool Ended { get; set; }

    public int LearnerTurns { get; set; }

    public int CorrectionCount { get; set; }

    /// <summary>Répliques dans l'ordre ; la liste est remplacée à chaque échange pour que EF la sauvegarde.</summary>
    public required IReadOnlyList<ConversationMessage> Messages { get; set; }
}
