using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Immersion;

/// <summary>Nature d'une ressource d'immersion (spec immersion, IM1).</summary>
public enum ResourceKind
{
    Video,
    Podcast,
    Article,

    /// <summary>Texte original lu dans l'application.</summary>
    Reading,
}

/// <summary>Ressource complète, pour l'administration et l'IA.</summary>
public sealed record ResourceDto(
    Guid Id,
    Guid ThemeId,
    string ThemeName,
    CefrLevel Level,
    ResourceKind Kind,
    string Title,
    string? Url,
    string? SourceName,
    string Summary,
    string? Text,
    int? DurationMinutes,
    ContentStatus Status,
    ContentSource Source,
    uint Version,
    DateTimeOffset UpdatedAt);

/// <summary>Ressource dans la liste de l'apprenant (sans le texte).</summary>
public sealed record ResourceSummaryDto(
    Guid Id,
    Guid ThemeId,
    string ThemeName,
    CefrLevel Level,
    ResourceKind Kind,
    string Title,
    string? SourceName,
    string Summary,
    int? DurationMinutes,
    bool HasText);

/// <summary>
/// Création ou modification d'une ressource. <c>Url</c> (https) est obligatoire sauf pour un texte lu dans
/// l'application ; <c>Text</c> (transcription ou texte, 6 000 caractères au plus) est obligatoire pour celui-ci.
/// </summary>
public sealed record SaveResourceRequest(
    Guid ThemeId,
    CefrLevel? Level,
    ResourceKind? Kind,
    string? Title,
    string? Url,
    string? SourceName,
    string? Summary,
    string? Text,
    int? DurationMinutes,
    uint? Version = null);

public sealed record ResourceQuery(Guid? ThemeId = null, CefrLevel? Level = null, ContentStatus? Status = null);

/// <summary>Mot cliqué dans une ressource, avec sa phrase.</summary>
public sealed record SaveWordRequest(string? Word, string? Sentence, Guid? ResourceId);

/// <summary>Mot gardé par l'apprenant ; <c>ItemId</c> : l'élément trouvé, dont les cartes sont en révision.</summary>
public sealed record SavedWordDto(
    Guid Id,
    string Word,
    string Sentence,
    Guid? ResourceId,
    string? ResourceTitle,
    Guid? ItemId,
    string? ItemEnglish,
    string? ItemFrench,
    DateTimeOffset CreatedAt);

/// <summary>Mot gardé le plus souvent, tous apprenants confondus, sans les identifier (IM7).</summary>
public sealed record FrequentSavedWordDto(string Word, string Sentence, int Learners, DateTimeOffset LastSavedAt, bool Covered);

public static class ImmersionErrorCodes
{
    public const string NotFound = "immersion.not_found";
    public const string WordNotFound = "immersion.word_not_found";
}
