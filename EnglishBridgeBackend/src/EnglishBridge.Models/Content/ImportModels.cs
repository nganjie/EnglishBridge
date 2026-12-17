namespace EnglishBridge.Models.Content;

/// <summary>Document d'import : domaines et thèmes retrouvés par leur nom, créés s'ils manquent.</summary>
public sealed record ImportDocument(IReadOnlyList<ImportDomain>? Domains);

public sealed record ImportDomain(string? Name, IReadOnlyList<ImportTheme>? Themes);

public sealed record ImportTheme(
    string? Name,
    string? Description,
    IReadOnlyList<ImportItem>? Items,
    IReadOnlyList<ImportLesson>? Lessons);

public sealed record ImportItem(
    CefrLevel? Level,
    ItemType? Type,
    string? English,
    string? French,
    string? Phonetic,
    string? Notes,
    IReadOnlyList<BilingualText>? Examples,
    string? HumanAudioUrl = null,
    bool PronunciationCheckNeeded = false);

public sealed record ImportLesson(
    CefrLevel? Level,
    string? Title,
    string? SummaryEn,
    string? SummaryFr,
    string? ExplanationEn,
    string? ExplanationFr,
    IReadOnlyList<BilingualText>? Examples,
    IReadOnlyList<BilingualText>? Pitfalls);

public sealed record ImportReport(
    bool DryRun,
    ImportCounts Created,
    IReadOnlyList<ImportSkipped> Skipped,
    IReadOnlyList<ImportError> Errors);

public sealed record ImportCounts(int Domains, int Themes, int Items, int Lessons);

/// <summary>Élément ou mini-cours ignoré car déjà présent ; <see cref="Path"/> le situe dans le document.</summary>
public sealed record ImportSkipped(string Path, string Code, string Label);

public sealed record ImportError(string Path, string Code);
