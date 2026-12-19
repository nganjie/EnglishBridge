namespace EnglishBridge.Models.Content;

/// <summary>Nature d'une ligne de la file de validation.</summary>
public enum ReviewKind
{
    Item,
    Lesson,
    Exercise,
}

/// <summary>Filtres de la file ; <see cref="Status"/> vaut « à vérifier » par défaut.</summary>
public sealed record ReviewQuery(
    ContentStatus? Status = null,
    ReviewKind? Kind = null,
    Guid? ThemeId = null,
    CefrLevel? Level = null,
    ItemType? Type = null,
    int Offset = 0,
    int Limit = 50);

/// <summary>
/// Ligne de la file : un élément (<see cref="Text"/> = anglais, <see cref="Translation"/> = français)
/// un mini-cours (<see cref="Text"/> = titre) ou un exercice (<see cref="Text"/> = énoncé, <see cref="Translation"/> = sa traduction) ;
/// <see cref="Type"/> n'est renseigné que pour un élément.
/// </summary>
public sealed record ReviewEntryDto(
    ReviewKind Kind,
    Guid Id,
    Guid ThemeId,
    string ThemeName,
    CefrLevel Level,
    ItemType? Type,
    string Text,
    string? Translation,
    ContentStatus Status,
    ContentSource Source,
    uint Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? HumanAudioUrl,
    bool PronunciationCheckNeeded,
    string? ImageUrl = null);

public sealed record ReviewCountDto(int Items, int Lessons, int Exercises);

/// <summary>Une ligne à traiter, avec la version lue (contrôle de concurrence).</summary>
public sealed record ReviewTarget(Guid Id, uint Version);

public sealed record ReviewSelection(IReadOnlyList<ReviewTarget>? Items, IReadOnlyList<ReviewTarget>? Lessons, IReadOnlyList<ReviewTarget>? Exercises = null);

public sealed record ReviewLineResult(ReviewKind Kind, Guid Id, bool Success, string? ErrorCode);

/// <summary>Résultat d'une validation ou d'un rejet par lot : chaque ligne est traitée seule.</summary>
public sealed record ReviewReport(int Succeeded, int Failed, IReadOnlyList<ReviewLineResult> Results);
