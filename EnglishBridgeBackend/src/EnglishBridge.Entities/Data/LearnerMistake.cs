using EnglishBridge.Models.Mistakes;
using EnglishBridge.Models.Writing;

namespace EnglishBridge.Entities.Data;

/// <summary>Erreur d'un apprenant relevée par l'IA, regroupée par texte fautif et correction (spec faux-amis, FA2).</summary>
public sealed class LearnerMistake : EntityBase
{
    public Guid UserId { get; init; }

    public required string Original { get; set; }

    public required string Correction { get; set; }

    public required string NormalizedOriginal { get; init; }

    public required string NormalizedCorrection { get; init; }

    public required string Explanation { get; set; }

    public MistakeCategory? Category { get; set; }

    /// <summary>Activité de la dernière occurrence.</summary>
    public MistakeSource Source { get; set; }

    public int Occurrences { get; set; }

    public DateTimeOffset FirstSeenAt { get; init; }

    public DateTimeOffset LastSeenAt { get; set; }
}
