namespace EnglishBridge.Models.Content;

/// <summary>Seul le contenu <see cref="Validated"/> est visible côté apprenant.</summary>
public enum ContentStatus
{
    PendingReview,
    Validated,
    Rejected,
}
