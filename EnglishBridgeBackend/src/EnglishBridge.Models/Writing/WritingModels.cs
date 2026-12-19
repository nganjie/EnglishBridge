using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Writing;

/// <summary>Une phrase de dictée : lue par la synthèse vocale du navigateur, jamais affichée avant la réponse (spec dictee-ecriture, DE2).</summary>
public sealed record DictationSentenceDto(Guid ItemId, int ExampleIndex, string Text);

public sealed record DictationDto(IReadOnlyList<DictationSentenceDto> Sentences);

public sealed record CheckDictationRequest(Guid ItemId, int ExampleIndex, string? Answer);

/// <summary>État d'un mot dans la correction d'une dictée.</summary>
public enum DictationWordStatus
{
    /// <summary>Mot juste.</summary>
    Ok,

    /// <summary>Mot attendu qui manque (ou mal écrit).</summary>
    Missing,

    /// <summary>Mot tapé en trop (ou mal écrit).</summary>
    Extra,
}

public sealed record DictationWordDto(string Text, DictationWordStatus Status);

/// <param name="Expected">La phrase, mot à mot, avec les mots manquants signalés.</param>
/// <param name="Given">La réponse, mot à mot, avec les mots en trop signalés.</param>
public sealed record DictationResultDto(
    bool Correct,
    string Sentence,
    string Translation,
    IReadOnlyList<DictationWordDto> Expected,
    IReadOnlyList<DictationWordDto> Given);

/// <summary>Sujet de rédaction proposé (spec dictee-ecriture, DE5).</summary>
public sealed record WritingPromptDto(string Id, CefrLevel Level, string Title, string Instructions, int MinWords, int MaxWords);

/// <param name="Available">Faux sans clé de l'API Anthropic : la rédaction n'est pas corrigée.</param>
/// <param name="RemainingToday">Corrections encore possibles aujourd'hui.</param>
public sealed record WritingOptionsDto(bool Available, int RemainingToday, CefrLevel Level, IReadOnlyList<WritingPromptDto> Prompts);

/// <param name="PromptId">Sujet proposé ; sinon <paramref name="Topic"/> donne le sujet libre.</param>
public sealed record SubmitWritingRequest(
    string? PromptId,
    string? Topic,
    string? Text);

/// <summary>Catégorie d'une erreur relevée dans une rédaction.</summary>
public enum MistakeCategory
{
    Grammar,
    Vocabulary,
    Spelling,
    Punctuation,
    Style,
}

/// <param name="Original">Passage fautif, tel qu'écrit.</param>
/// <param name="Correction">Passage corrigé.</param>
/// <param name="Explanation">Explication en français.</param>
public sealed record WritingMistake(string Original, string Correction, MistakeCategory Category, string Explanation);

/// <summary>Correction d'une rédaction par l'IA (spec dictee-ecriture, DE6) ; gardée telle quelle.</summary>
/// <param name="Corrected">Texte avec les seules corrections nécessaires.</param>
/// <param name="Natural">Formulation plus naturelle.</param>
/// <param name="Feedback">Commentaire encourageant, en français.</param>
/// <param name="EstimatedLevel">Niveau estimé du texte.</param>
public sealed record WritingCorrection(
    string Corrected,
    string Natural,
    IReadOnlyList<WritingMistake> Mistakes,
    string Feedback,
    CefrLevel? EstimatedLevel);

public sealed record WritingDto(Guid Id, DateTimeOffset CreatedAt, string Topic, string Text, WritingCorrection Correction, int RemainingToday);

public sealed record WritingSummaryDto(Guid Id, DateTimeOffset CreatedAt, string Topic, int WordCount, int MistakeCount);

/// <summary>Codes d'erreur de la dictée et de la rédaction.</summary>
public static class WritingErrorCodes
{
    public const string InvalidRequest = "writing.invalid_request";

    public const string NotFound = "writing.not_found";

    /// <summary>Pas de clé de l'API Anthropic : la correction est désactivée sur ce serveur.</summary>
    public const string Unavailable = "writing.unavailable";

    /// <summary>Limite quotidienne de corrections atteinte (DE9).</summary>
    public const string DailyLimit = "writing.daily_limit";

    /// <summary>L'IA n'a pas pu corriger le texte (panne, refus) ; rien n'est compté.</summary>
    public const string CorrectionFailed = "writing.correction_failed";
}
