using EnglishBridge.Models.Content;

namespace EnglishBridge.Entities.Data;

/// <summary>Mini-cours bilingue d'un thème à un niveau.</summary>
public sealed class Lesson : ContentEntity
{
    public Guid ThemeId { get; set; }

    public Theme? Theme { get; set; }

    public CefrLevel Level { get; set; }

    public required string Title { get; set; }

    public required string SummaryEn { get; set; }

    public required string SummaryFr { get; set; }

    public required string ExplanationEn { get; set; }

    public required string ExplanationFr { get; set; }

    public List<BilingualText> Examples { get; set; } = [];

    public List<BilingualText> Pitfalls { get; set; } = [];

    public ContentStatus Status { get; set; }

    public ContentSource Source { get; set; }
}
