using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Statut et source d'un nouveau contenu, d'après son auteur : ce que j'écris est validé,
/// ce que l'IA écrit attend ma vérification (cahier des charges, « Enrichissement du contenu par l'IA »).
/// </summary>
internal static class ContentAuthorship
{
    public static (ContentStatus Status, ContentSource Source) For(ICurrentUserService currentUser)
        => currentUser.ActorType == ActorType.Ai
            ? (ContentStatus.PendingReview, ContentSource.Ai)
            : (ContentStatus.Validated, ContentSource.Manual);
}
