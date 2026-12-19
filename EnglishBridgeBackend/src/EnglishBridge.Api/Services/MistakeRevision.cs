using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Entities.Extensions;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Mistakes;
using EnglishBridge.Models.Study;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Erreurs corrigées par l'IA (rédaction DE7, conversation CI8) : une correction qui est exactement un élément publié
/// renvoie la carte « produire » de cet élément en révision ; chaque erreur rejoint les pièges de l'apprenant
/// (spec faux-amis, FA2). Les changements sont ajoutés au contexte, sans enregistrer.
/// </summary>
internal static class MistakeRevision
{
    public const int TextMaxLength = 200;
    public const int ExplanationMaxLength = 500;

    public static async Task ApplyAsync(
        EnglishBridgeDataContext db,
        IFsrsScheduler fsrs,
        Guid userId,
        IReadOnlyList<MistakeNote> mistakes,
        DateTimeOffset now,
        ReviewOrigin origin,
        MistakeSource source,
        CancellationToken ct)
    {
        await RecordAsync(db, userId, mistakes, now, source, ct);

        var keys = mistakes
            .Select(m => TextNormalization.Normalize(m.Correction))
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

    /// <summary>Ajoute chaque erreur aux pièges de l'apprenant, ou compte une occurrence de plus.</summary>
    private static async Task RecordAsync(
        EnglishBridgeDataContext db,
        Guid userId,
        IReadOnlyList<MistakeNote> mistakes,
        DateTimeOffset now,
        MistakeSource source,
        CancellationToken ct)
    {
        var notes = mistakes
            .Select(m => (Note: m, Original: Key(m.Original), Correction: Key(m.Correction)))
            .Where(m => m.Original.Length > 0 && m.Correction.Length > 0 && m.Original != m.Correction)
            .DistinctBy(m => (m.Original, m.Correction))
            .ToList();
        if (notes.Count == 0)
        {
            return;
        }

        var originals = notes.Select(n => n.Original).Distinct().ToList();
        var existing = await db.LearnerMistakes
            .Where(m => m.UserId == userId && originals.Contains(m.NormalizedOriginal))
            .ToListAsync(ct);
        foreach (var (note, original, correction) in notes)
        {
            var explanation = Clip(note.Explanation, ExplanationMaxLength);
            if (existing.FirstOrDefault(m => m.NormalizedOriginal == original && m.NormalizedCorrection == correction) is { } known)
            {
                known.Occurrences++;
                known.LastSeenAt = now;
                known.Source = source;
                known.Original = Clip(note.Original, TextMaxLength);
                known.Correction = Clip(note.Correction, TextMaxLength);
                known.Explanation = explanation.Length > 0 ? explanation : known.Explanation;
                known.Category = note.Category ?? known.Category;
                continue;
            }

            db.LearnerMistakes.Add(new LearnerMistake
            {
                UserId = userId,
                Original = Clip(note.Original, TextMaxLength),
                Correction = Clip(note.Correction, TextMaxLength),
                NormalizedOriginal = original,
                NormalizedCorrection = correction,
                Explanation = explanation,
                Category = note.Category,
                Source = source,
                Occurrences = 1,
                FirstSeenAt = now,
                LastSeenAt = now,
            });
        }
    }

    private static string Key(string text) => Clip(TextNormalization.Normalize(text), TextMaxLength);

    private static string Clip(string? text, int max)
    {
        var value = (text ?? string.Empty).Trim();
        return value.Length <= max ? value : value[..max];
    }
}
