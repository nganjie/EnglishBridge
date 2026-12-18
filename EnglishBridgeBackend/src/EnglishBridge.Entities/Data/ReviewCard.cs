using EnglishBridge.Models.Study;

namespace EnglishBridge.Entities.Data;

/// <summary>
/// Carte de révision : un élément révisé par un apprenant sous une compétence.
/// Ce n'est pas du contenu : pas de suppression logique ni de journal des actions.
/// </summary>
public sealed class ReviewCard : EntityBase
{
    public Guid UserId { get; init; }

    public Guid ItemId { get; init; }

    public Item? Item { get; set; }

    public Skill Skill { get; init; }

    public CardState State { get; set; }

    /// <summary>Étape d'apprentissage ou de réapprentissage ; null en Review.</summary>
    public int? Step { get; set; }

    /// <summary>Stabilité FSRS en jours ; null tant que la carte n'a jamais été notée.</summary>
    public double? Stability { get; set; }

    public double? Difficulty { get; set; }

    public DateTimeOffset Due { get; set; }

    public DateTimeOffset? LastReview { get; set; }

    public int Reps { get; set; }

    /// <summary>Nombre d'oublis : notes À revoir données en Review.</summary>
    public int Lapses { get; set; }

    public DateTimeOffset CreatedAt { get; init; }
}
