using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Ai;

/// <summary>
/// Catalogue vu par l'IA : tous les domaines et thèmes (actifs ou non), avec leurs versions
/// (pour les modifier) et le nombre d'éléments et de mini-cours par niveau et par statut.
/// </summary>
public sealed record AiCatalogDomainDto(
    Guid Id,
    string Name,
    int Position,
    bool IsActive,
    uint Version,
    IReadOnlyList<AiCatalogThemeDto> Themes);

public sealed record AiCatalogThemeDto(
    Guid Id,
    string Name,
    string? Description,
    int Position,
    bool IsActive,
    uint Version,
    IReadOnlyList<ContentCountDto> Counts);

/// <summary>Nombre d'éléments et de mini-cours d'un thème pour un niveau et un statut.</summary>
public sealed record ContentCountDto(CefrLevel Level, ContentStatus Status, int Items, int Lessons, int Exercises = 0);

/// <summary>Tout le contenu d'un thème (tous statuts), éventuellement limité à un niveau.</summary>
public sealed record AiThemeContentDto(
    Guid ThemeId,
    string ThemeName,
    IReadOnlyList<ItemDto> Items,
    IReadOnlyList<LessonDto> Lessons,
    IReadOnlyList<ExerciseDto> Exercises);

/// <summary>Ajout par lot dans un thème, à un seul niveau (50 éléments au plus).</summary>
public sealed record AddItemsRequest(CefrLevel? Level, IReadOnlyList<NewItemRequest>? Items);

public sealed record NewItemRequest(
    ItemType? Type,
    string? English,
    string? French,
    string? Phonetic,
    string? Notes,
    IReadOnlyList<BilingualText>? Examples,
    string? HumanAudioUrl = null,
    bool PronunciationCheckNeeded = false,
    string? ImageUrl = null,
    string? ImageCredit = null);

public enum AddItemOutcome
{
    Created,
    Duplicate,
    Invalid,
}

/// <summary>
/// Résultat d'un élément du lot. <see cref="Item"/> est l'élément créé, ou l'élément existant
/// (avec son statut) en cas de doublon ; <see cref="Details"/> donne les champs invalides.
/// </summary>
public sealed record AddItemResult(
    int Index,
    string? English,
    AddItemOutcome Outcome,
    string? ErrorCode,
    ItemDto? Item,
    object? Details);

public sealed record AddItemsReport(int Created, int Duplicates, int Invalid, IReadOnlyList<AddItemResult> Results);
