namespace EnglishBridge.Models.Content;

/// <summary>Document d'import : domaines et thèmes retrouvés par leur nom, créés s'ils manquent.</summary>
public sealed record ImportDocument(IReadOnlyList<ImportDomain>? Domains);

public sealed record ImportDomain(string? Name, IReadOnlyList<ImportTheme>? Themes);

public sealed record ImportTheme(
    string? Name,
    string? Description,
    IReadOnlyList<ImportItem>? Items,
    IReadOnlyList<ImportLesson>? Lessons,
    IReadOnlyList<ImportExercise>? Exercises = null,
    IReadOnlyList<ImportResource>? Resources = null);

public sealed record ImportItem(
    CefrLevel? Level,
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

public sealed record ImportLesson(
    CefrLevel? Level,
    string? Title,
    string? SummaryEn,
    string? SummaryFr,
    string? ExplanationEn,
    string? ExplanationFr,
    IReadOnlyList<BilingualText>? Examples,
    IReadOnlyList<BilingualText>? Pitfalls,
    string? ImageUrl = null,
    string? ImageCredit = null);

/// <summary>
/// Exercice d'un thème : <see cref="Items"/> désigne les éléments liés par leur texte anglais, <see cref="Lesson"/>
/// le mini-cours lié par son titre, tous deux dans ce thème (en base ou plus haut dans le document).
/// </summary>
public sealed record ImportExercise(
    CefrLevel? Level,
    ExerciseType? Type,
    TranslationDirection? Direction,
    string? Prompt,
    string? PromptTranslation,
    IReadOnlyList<string>? Choices,
    IReadOnlyList<string>? Answers,
    string? Explanation,
    IReadOnlyList<string>? Items,
    string? Lesson,
    string? ImageUrl = null,
    string? ImageCredit = null);

/// <summary>Ressource d'immersion d'un thème, retrouvée par son titre et son niveau (spec export, EX2).</summary>
public sealed record ImportResource(
    CefrLevel? Level,
    EnglishBridge.Models.Immersion.ResourceKind? Kind,
    string? Title,
    string? Url,
    string? SourceName,
    string? Summary,
    string? Text,
    int? DurationMinutes);

public sealed record ImportReport(
    bool DryRun,
    ImportCounts Created,
    IReadOnlyList<ImportSkipped> Skipped,
    IReadOnlyList<ImportError> Errors);

public sealed record ImportCounts(int Domains, int Themes, int Items, int Lessons, int Exercises = 0, int Resources = 0);

/// <summary>Élément, mini-cours ou exercice ignoré car déjà présent ; <see cref="Path"/> le situe dans le document.</summary>
public sealed record ImportSkipped(string Path, string Code, string Label);

public sealed record ImportError(string Path, string Code);
