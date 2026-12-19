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

    /// <summary>La carte « produire » d'un élément nouveau arrive après d'autres étapes.</summary>
    private static readonly TimeSpan ProduceDelay = TimeSpan.FromMinutes(5);

    /// <summary>La carte « écouter » arrive après la carte « produire » (spec revision-a-la-demande, A6).</summary>
    private static readonly TimeSpan ListenDelay = TimeSpan.FromMinutes(10);

    /// <summary>La carte « dire » arrive après les autres (spec prononciation, PR6).</summary>
    private static readonly TimeSpan SpeakDelay = TimeSpan.FromMinutes(15);

    /// <summary>Les quatre cartes d'un élément qu'un apprenant découvre, à enregistrer par l'appelant.</summary>
    public static ReviewCard[] Introduce(Guid userId, Guid itemId, DateTimeOffset now) =>
    [
        NewCard(userId, itemId, Skill.Recognize, now, now),
        NewCard(userId, itemId, Skill.Produce, now + ProduceDelay, now),
        NewCard(userId, itemId, Skill.Listen, now + ListenDelay, now),
        NewCard(userId, itemId, Skill.Speak, now + SpeakDelay, now),
    ];

    private static ReviewCard NewCard(Guid userId, Guid itemId, Skill skill, DateTimeOffset due, DateTimeOffset now)
    {
        var fresh = FsrsCard.New(due);
        return new ReviewCard
        {
            UserId = userId,
            ItemId = itemId,
            Skill = skill,
            State = fresh.State,
            Step = fresh.Step,
            Due = due,
            CreatedAt = now,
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
