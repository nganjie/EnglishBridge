namespace EnglishBridge.Models.Content;

/// <summary>Nature d'une ligne de la file de validation.</summary>
public enum ReviewKind
{
    Item,
    Lesson,
    Exercise,

    /// <summary>Ressource d'immersion (spec immersion, IM2).</summary>
    Resource,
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
/// un mini-cours (<see cref="Text"/> = titre), un exercice (<see cref="Text"/> = énoncé, <see cref="Translation"/> = sa traduction)
/// ou une ressource d'immersion (<see cref="Text"/> = titre, <see cref="Translation"/> = résumé, <see cref="Link"/> = son lien) ;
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
    string? ImageUrl = null,
    string? Link = null);

public sealed record ReviewCountDto(int Items, int Lessons, int Exercises, int Resources = 0);

/// <summary>Une ligne à traiter, avec la version lue (contrôle de concurrence).</summary>
public sealed record ReviewTarget(Guid Id, uint Version);

/// <summary>Lignes à valider ou rejeter ; <see cref="Reason"/> : motif d'un rejet (500 caractères au plus), lu par l'IA.</summary>
public sealed record ReviewSelection(IReadOnlyList<ReviewTarget>? Items, IReadOnlyList<ReviewTarget>? Lessons, IReadOnlyList<ReviewTarget>? Exercises = null, IReadOnlyList<ReviewTarget>? Resources = null, string? Reason = null);

public sealed record ReviewLineResult(ReviewKind Kind, Guid Id, bool Success, string? ErrorCode);

/// <summary>Résultat d'une validation ou d'un rejet par lot : chaque ligne est traitée seule.</summary>
/// <summary>Résultat de « Tout valider » : nombre de contenus passés à « validé », par nature.</summary>
public sealed record ValidateAllReport(int Items, int Lessons, int Exercises, int Resources)
{
    public int Total => Items + Lessons + Exercises + Resources;
}

public sealed record ReviewReport(int Succeeded, int Failed, IReadOnlyList<ReviewLineResult> Results);
