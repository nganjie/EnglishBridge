namespace EnglishBridge.Models.Content;

public sealed record ItemDto(
    Guid Id,
    Guid ThemeId,
    CefrLevel Level,
    ItemType Type,
    string English,
    string French,
    string? Phonetic,
    string? HumanAudioUrl,
    bool PronunciationCheckNeeded,
    ContentStatus Status,
    ContentSource Source,
    string? Notes,
    IReadOnlyList<BilingualText> Examples,
    uint Version,
    DateTimeOffset UpdatedAt,
    string? ImageUrl = null,
    string? ImageCredit = null);

/// <summary>
/// Création (sans <see cref="Version"/>) ou modification (avec la version lue). Une modification
/// remplace tous les champs : un lien audio ou une image absents sont effacés.
/// </summary>
public sealed record SaveItemRequest(
    Guid ThemeId,
    CefrLevel? Level,
    ItemType? Type,
    string? English,
    string? French,
    string? Phonetic,
    string? Notes,
    IReadOnlyList<BilingualText>? Examples,
    uint? Version = null,
    string? HumanAudioUrl = null,
    bool PronunciationCheckNeeded = false,
    string? ImageUrl = null,
    string? ImageCredit = null);

public sealed record ItemQuery(
    Guid? ThemeId = null,
    CefrLevel? Level = null,
    ItemType? Type = null,
    ContentStatus? Status = null,
    string? Q = null,
    int Offset = 0,
    int Limit = 50);
