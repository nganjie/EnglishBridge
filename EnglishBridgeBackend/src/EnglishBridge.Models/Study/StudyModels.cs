using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Study;

/// <summary>Nature de l'étape suivante de la session.</summary>
public enum StudyStepKind
{
    /// <summary>Présentation d'un élément nouveau, avant la création de ses cartes.</summary>
    Present,

    /// <summary>Carte à réviser.</summary>
    Card,

    /// <summary>Plus rien à faire aujourd'hui.</summary>
    Done,
}

/// <summary>Compteurs du jour (dans le fuseau de l'apprenant) et étape suivante.</summary>
public sealed record StudySessionDto(StudyCountsDto Counts, StudyStepDto Step);

/// <param name="Due">Cartes dues maintenant, dans la limite du quota de révisions restant.</param>
/// <param name="NewRemaining">Éléments nouveaux encore proposés aujourd'hui.</param>
/// <param name="Reviewed">Réponses données aujourd'hui.</param>
/// <param name="Correct">Réponses du jour autres que « À revoir ».</param>
/// <param name="NewSeen">Éléments nouveaux présentés aujourd'hui.</param>
public sealed record StudyCountsDto(int Due, int NewRemaining, int Reviewed, int Correct, int NewSeen);

/// <summary>Une présentation porte <see cref="Item"/> ; une carte porte <see cref="Item"/> et <see cref="Card"/>.</summary>
public sealed record StudyStepDto(StudyStepKind Kind, StudyItemDto? Item = null, StudyCardDto? Card = null);

public sealed record StudyItemDto(
    Guid Id,
    Guid ThemeId,
    string ThemeName,
    CefrLevel Level,
    ItemType Type,
    string English,
    string French,
    string? Phonetic,
    string? HumanAudioUrl,
    IReadOnlyList<BilingualText> Examples);

/// <param name="Reps">Nombre de réponses déjà données : à renvoyer avec la note (protection contre le double envoi).</param>
/// <param name="Intervals">Intervalle, en secondes, que produirait chaque note.</param>
public sealed record StudyCardDto(Guid Id, Skill Skill, CardState State, int Reps, IReadOnlyList<RatingIntervalDto> Intervals);

public sealed record RatingIntervalDto(ReviewRating Rating, long Seconds);

/// <param name="Reps">Valeur lue dans la carte affichée.</param>
public sealed record AnswerCardRequest(ReviewRating? Rating, int Reps, int? DurationMs = null);

public sealed record CheckAnswerRequest(string? Answer);

/// <param name="Expected">Forme attendue, telle qu'écrite dans le contenu.</param>
public sealed record CheckAnswerDto(bool Correct, string Expected);
