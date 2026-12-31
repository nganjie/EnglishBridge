namespace EnglishBridge.Models.Content;

/// <summary>Exercice : énoncé, choix (QCM), réponses acceptées, explication, éléments et mini-cours liés.</summary>
public sealed record ExerciseDto(
    Guid Id,
    Guid ThemeId,
    CefrLevel Level,
    ExerciseType Type,
    TranslationDirection? Direction,
    string Prompt,
    string? PromptTranslation,
    IReadOnlyList<string> Choices,
    IReadOnlyList<string> Answers,
    string? Explanation,
    IReadOnlyList<Guid> ItemIds,
    Guid? LessonId,
    ContentStatus Status,
    ContentSource Source,
    uint Version,
    DateTimeOffset UpdatedAt,
    string? ImageUrl = null,
    string? ImageCredit = null);

/// <summary>
/// Création ou remplacement d'un exercice. QCM : 3 à 5 <see cref="Choices"/>, réponses prises parmi eux ;
/// phrase à compléter : « ___ » une fois dans <see cref="Prompt"/> ; traduction : <see cref="Direction"/> ;
/// mots à ordonner : la première réponse donne les mots.
/// </summary>
public sealed record SaveExerciseRequest(
    Guid ThemeId,
    CefrLevel? Level,
    ExerciseType? Type,
    TranslationDirection? Direction,
    string? Prompt,
    string? PromptTranslation,
    IReadOnlyList<string>? Choices,
    IReadOnlyList<string>? Answers,
    string? Explanation,
    IReadOnlyList<Guid>? ItemIds,
    Guid? LessonId,
    uint? Version = null,
    string? ImageUrl = null,
    string? ImageCredit = null);

/// <summary>Filtres de l'administration.</summary>
public sealed record ExerciseQuery(Guid? ThemeId = null, CefrLevel? Level = null, ExerciseType? Type = null, ContentStatus? Status = null);
