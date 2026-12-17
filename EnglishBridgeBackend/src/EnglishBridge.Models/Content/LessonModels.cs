namespace EnglishBridge.Models.Content;

/// <summary>Mini-cours bilingue : résumé, explication, exemples et pièges.</summary>
public sealed record LessonDto(
    Guid Id,
    Guid ThemeId,
    CefrLevel Level,
    string Title,
    string SummaryEn,
    string SummaryFr,
    string ExplanationEn,
    string ExplanationFr,
    IReadOnlyList<BilingualText> Examples,
    IReadOnlyList<BilingualText> Pitfalls,
    ContentStatus Status,
    ContentSource Source,
    uint Version,
    DateTimeOffset UpdatedAt);

public sealed record SaveLessonRequest(
    Guid ThemeId,
    CefrLevel? Level,
    string? Title,
    string? SummaryEn,
    string? SummaryFr,
    string? ExplanationEn,
    string? ExplanationFr,
    IReadOnlyList<BilingualText>? Examples,
    IReadOnlyList<BilingualText>? Pitfalls,
    uint? Version = null);
