using EnglishBridge.Models.Writing;

namespace EnglishBridge.Entities.Data;

/// <summary>Rédaction d'un apprenant et sa correction par l'IA (spec dictee-ecriture, DE6 à DE8).</summary>
public sealed class Writing : EntityBase
{
    public Guid UserId { get; init; }

    /// <summary>Sujet proposé, s'il y en a un.</summary>
    public string? PromptId { get; init; }

    public required string Topic { get; init; }

    public required string Text { get; init; }

    public int WordCount { get; init; }

    public required WritingCorrection Correction { get; init; }

    public int MistakeCount { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
