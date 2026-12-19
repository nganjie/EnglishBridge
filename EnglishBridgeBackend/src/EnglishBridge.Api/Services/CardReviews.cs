using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Study;

namespace EnglishBridge.Api.Services;

/// <summary>Notation d'une carte par FSRS et état d'un élément, communs à la session et aux tests.</summary>
internal static class CardReviews
{
    /// <summary>Applique la note à la carte et renvoie la ligne de journal à enregistrer.</summary>
    public static ReviewLog Apply(this IFsrsScheduler fsrs, ReviewCard card, ReviewRating rating, DateTimeOffset now, ReviewOrigin origin, int? durationMs = null)
    {
        var before = card.State;
        var next = fsrs.Review(ToFsrs(card), rating, now);
        card.State = next.State;
        card.Step = next.Step;
        card.Stability = next.Stability;
        card.Difficulty = next.Difficulty;
        card.Due = next.Due;
        card.LastReview = next.LastReview;
        card.Reps++;
        if (before == CardState.Review && rating == ReviewRating.Again)
        {
            card.Lapses++;
        }

        return new ReviewLog
        {
            CardId = card.Id,
            Rating = rating,
            ReviewedAt = now,
            DurationMs = durationMs is > 0 ? durationMs : null,
            StateBefore = before,
            StabilityAfter = next.Stability!.Value,
            DifficultyAfter = next.Difficulty!.Value,
            DueAfter = next.Due,
            Origin = origin,
        };
    }

    /// <summary>
    /// Compétences qui décident de l'état d'un élément : « écouter » n'en fait pas partie, pour ne pas faire
    /// redescendre un élément déjà acquis (spec revision-a-la-demande, A7).
    /// </summary>
    public static bool CountsForMastery(Skill skill) => skill is Skill.Recognize or Skill.Produce;

    /// <summary>Carte affichée, avec l'intervalle que produirait chaque note.</summary>
    public static StudyCardDto ToDto(this IFsrsScheduler fsrs, ReviewCard card, DateTimeOffset now)
    {
        var intervals = fsrs.PreviewIntervals(ToFsrs(card), now)
            .OrderBy(p => p.Key)
            .Select(p => new RatingIntervalDto(p.Key, (long)Math.Round(p.Value.TotalSeconds)))
            .ToList();
        return new StudyCardDto(card.Id, card.Skill, card.State, card.Reps, intervals);
    }

    /// <summary>Élément tel qu'une carte l'affiche ; <see cref="Item.Theme"/> doit être chargé.</summary>
    public static StudyItemDto ToStudyItem(Item item)
        => new(item.Id, item.ThemeId, item.Theme!.Name, item.Level, item.Type, item.English, item.French, item.Phonetic, item.HumanAudioUrl, item.Examples, item.ImageUrl, item.ImageCredit);

    public static FsrsCard ToFsrs(ReviewCard card)
        => new(card.State, card.Step, card.Stability, card.Difficulty, card.Due, card.LastReview);

    /// <summary>La plus faible stabilité des cartes de l'élément décide ; une carte jamais notée le laisse en apprentissage.</summary>
    public static MasteryState StateOf(IReadOnlyCollection<double?> stabilities, LearningOptions settings)
    {
        if (stabilities.Count == 0)
        {
            return MasteryState.New;
        }

        if (stabilities.Any(s => s is null))
        {
            return MasteryState.Learning;
        }

        var weakest = stabilities.Min()!.Value;
        return weakest >= settings.MasteredDays ? MasteryState.Mastered
            : weakest >= settings.AcquiredDays ? MasteryState.Acquired
            : MasteryState.Learning;
    }
}
