using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Tests;

/// <summary>Origine d'une question.</summary>
public enum QuestionSource
{
    /// <summary>Générée : « que veut dire… ? » (QCM, ou à taper faute de distracteurs).</summary>
    ItemMeaning,

    /// <summary>Générée : « comment dit-on… ? », anglais à taper.</summary>
    ItemProduce,

    /// <summary>Tirée d'un exercice écrit.</summary>
    Exercise,
}

/// <summary>
/// Question d'un passage, gardée telle quelle dans l'instantané : une reprise affiche la même chose,
/// et la correction ne dépend pas d'une modification ultérieure du contenu.
/// </summary>
/// <param name="Prompt">Énoncé affiché (mot, phrase, phrase à trou).</param>
/// <param name="Hint">Aide affichée sous l'énoncé (traduction de l'énoncé d'un exercice).</param>
/// <param name="Options">Choix (QCM) ou mots mélangés (ordre).</param>
/// <param name="Answers">Réponses acceptées, la première affichée à la correction ; jamais envoyées avant.</param>
/// <param name="ItemIds">Éléments évalués : leurs cartes sont notées « À revoir » en cas d'erreur à un test.</param>
public sealed record TestQuestion(
    QuestionFormat Format,
    QuestionSource Source,
    string Prompt,
    string? Hint,
    IReadOnlyList<string> Options,
    IReadOnlyList<string> Answers,
    string? Explanation,
    IReadOnlyList<Guid> ItemIds,
    Guid? ExerciseId = null,
    ExerciseType? ExerciseType = null,
    TranslationDirection? Direction = null,
    string? ImageUrl = null,
    string? ImageCredit = null);
