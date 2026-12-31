using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Tests;

/// <summary>Élément vu par la composition des questions.</summary>
public sealed record QuestionItem(Guid Id, Guid ThemeId, CefrLevel Level, string English, string French);

/// <summary>Exercice validé vu par la composition des questions.</summary>
public sealed record QuestionExercise(
    Guid Id,
    ExerciseType Type,
    TranslationDirection? Direction,
    string Prompt,
    string? PromptTranslation,
    IReadOnlyList<string> Choices,
    IReadOnlyList<string> Answers,
    string? Explanation,
    IReadOnlyList<Guid> ItemIds,
    string? ImageUrl = null,
    string? ImageCredit = null);
