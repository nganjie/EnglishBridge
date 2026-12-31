using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Ai;

/// <summary>Exercice d'un ajout par lot (thème et niveau communs au lot).</summary>
public sealed record NewExerciseRequest(
    ExerciseType? Type,
    TranslationDirection? Direction,
    string? Prompt,
    string? PromptTranslation,
    IReadOnlyList<string>? Choices,
    IReadOnlyList<string>? Answers,
    string? Explanation,
    IReadOnlyList<Guid>? ItemIds,
    Guid? LessonId,
    string? ImageUrl = null,
    string? ImageCredit = null);

/// <param name="Outcome">created, duplicate ou invalid.</param>
/// <param name="Error">Enveloppe de refus de l'API (code et champs en erreur).</param>
public sealed record AddExerciseResult(int Index, string? Prompt, string Outcome, string? Error);

public sealed record AddExercisesReport(int Created, int Duplicates, int Invalid, IReadOnlyList<AddExerciseResult> Results);
