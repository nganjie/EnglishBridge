using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Extensions;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Erreurs corrigées par l'IA (rédaction DE7, conversation CI8) : une correction qui est exactement un élément publié
/// renvoie la carte « produire » de cet élément en révision. Les journaux sont ajoutés au contexte, sans enregistrer.
/// </summary>
internal static class MistakeRevision
{
    public static async Task ApplyAsync(
        EnglishBridgeDataContext db,
        IFsrsScheduler fsrs,
        Guid userId,
        IEnumerable<string> corrections,
        DateTimeOffset now,
        ReviewOrigin origin,
        CancellationToken ct)
    {
        var keys = corrections
            .Select(TextNormalization.Normalize)
            .Where(k => k.Length > 0)
            .Distinct()
            .ToList();
        if (keys.Count == 0)
        {
            return;
        }

        var itemIds = db.Items.Where(i => keys.Contains(i.NormalizedEnglish) && i.Status == ContentStatus.Validated).Select(i => i.Id);
        var cards = await db.ReviewCards.Where(c => c.UserId == userId && c.Skill == Skill.Produce && itemIds.Contains(c.ItemId)).ToListAsync(ct);
        foreach (var card in cards)
        {
            db.ReviewLogs.Add(fsrs.Apply(card, ReviewRating.Again, now, origin));
        }
    }
}
