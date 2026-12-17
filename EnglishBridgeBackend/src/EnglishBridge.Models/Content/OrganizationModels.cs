namespace EnglishBridge.Models.Content;

/// <summary>Domaine vu par l'administration : tous ses thèmes, actifs ou non.</summary>
public sealed record DomainTreeDto(
    Guid Id,
    string Name,
    int Position,
    bool IsActive,
    uint Version,
    IReadOnlyList<ThemeDto> Themes);

public sealed record ThemeDto(
    Guid Id,
    Guid DomainId,
    string Name,
    string? Description,
    int Position,
    bool IsActive,
    uint Version,
    int ItemCount,
    int LessonCount);

public sealed record CreateDomainRequest(string? Name);

public sealed record UpdateDomainRequest(string? Name, bool IsActive, uint Version);

public sealed record CreateThemeRequest(Guid DomainId, string? Name, string? Description);

/// <summary>Un autre <see cref="DomainId"/> déplace le thème (placé en dernier dans son nouveau domaine).</summary>
public sealed record UpdateThemeRequest(Guid DomainId, string? Name, string? Description, bool IsActive, uint Version);

/// <summary>Nouvel ordre : doit contenir exactement les identifiants concernés.</summary>
public sealed record ReorderRequest(IReadOnlyList<Guid>? Ids);

/// <summary>Domaine actif vu par l'apprenant.</summary>
public sealed record CatalogDomainDto(Guid Id, string Name, IReadOnlyList<CatalogThemeDto> Themes);

/// <summary>Thème du catalogue apprenant, avec le nombre d'éléments et de mini-cours validés par niveau.</summary>
public sealed record CatalogThemeDto(
    Guid Id,
    string Name,
    string? Description,
    IReadOnlyList<LevelCountDto> ItemCounts,
    IReadOnlyList<LevelCountDto> LessonCounts);

public sealed record LevelCountDto(CefrLevel Level, int Count);
