using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Tests;

/// <summary>Codes d'erreur stables des tests et du mini-quiz.</summary>
public static class TestErrorCodes
{
    /// <summary>Passage inconnu ou d'un autre apprenant.</summary>
    public const string NotFound = "test.not_found";

    /// <summary>Test pas encore ouvert (éléments à voir) ou mini-quiz non proposé aujourd'hui.</summary>
    public const string NotAvailable = "test.not_available";

    public const string AlreadyFinished = "test.already_finished";

    public const string InvalidRequest = "test.invalid_request";
}

/// <summary>Question telle qu'affichée : sans réponse attendue ni explication.</summary>
public sealed record QuestionDto(
    int Index,
    QuestionFormat Format,
    QuestionSource Source,
    string Prompt,
    string? Hint,
    IReadOnlyList<string> Options,
    ExerciseType? ExerciseType,
    TranslationDirection? Direction,
    string? ImageUrl = null,
    string? ImageCredit = null);

/// <summary>Correction d'une question.</summary>
/// <param name="Expected">Réponse attendue affichée (la première acceptée).</param>
public sealed record QuestionResultDto(int Index, string? Answer, bool Correct, string Expected, string? Explanation);

/// <summary>Un passage ; <see cref="Results"/> n'est rempli qu'une fois terminé.</summary>
/// <param name="Answers">Réponses déjà données, dans l'ordre des questions (null = sans réponse).</param>
public sealed record TestAttemptDto(
    Guid Id,
    TestKind Kind,
    Guid? ThemeId,
    string? ThemeName,
    CefrLevel? Level,
    IReadOnlyList<QuestionDto> Questions,
    IReadOnlyList<string?> Answers,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    int? Score,
    bool Passed,
    IReadOnlyList<QuestionResultDto>? Results);

public sealed record AnswerQuestionRequest(string? Answer);

/// <summary>Réponse enregistrée ; <see cref="Result"/> n'est renseigné que pour le mini-quiz (correction immédiate).</summary>
public sealed record AnswerQuestionDto(int Index, QuestionResultDto? Result);

public sealed record StartThemeTestRequest(CefrLevel? Level);

/// <summary>Un passage terminé.</summary>
public sealed record TestHistoryDto(Guid Id, DateTimeOffset CompletedAt, int Score, bool Passed);

/// <summary>Un test de fin de thème terminé, pour l'historique du tableau de bord (spec tableau-de-bord, T10).</summary>
public sealed record TestHistoryEntryDto(Guid Id, Guid ThemeId, string ThemeName, CefrLevel Level, DateTimeOffset CompletedAt, int Score, bool Passed);

/// <summary>Test de fin de thème à un niveau, pour l'apprenant connecté.</summary>
/// <param name="ItemCount">Éléments validés du thème à ce niveau.</param>
/// <param name="Unseen">Éléments encore jamais vus : le test s'ouvre à 0.</param>
/// <param name="AcquiredPercent">Part des éléments acquis ou maîtrisés.</param>
/// <param name="Validated">Test réussi et assez d'éléments acquis (thème validé).</param>
/// <param name="InProgressId">Passage commencé, à reprendre.</param>
public sealed record ThemeTestStatusDto(
    Guid ThemeId,
    CefrLevel Level,
    int ItemCount,
    int Unseen,
    bool Available,
    int? BestScore,
    bool Passed,
    int AcquiredPercent,
    bool Validated,
    Guid? InProgressId,
    IReadOnlyList<TestHistoryDto> History);
