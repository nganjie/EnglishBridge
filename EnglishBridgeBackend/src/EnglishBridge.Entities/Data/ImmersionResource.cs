using EnglishBridge.Models.Content;
using EnglishBridge.Models.Immersion;

namespace EnglishBridge.Entities.Data;

/// <summary>Vidéo, podcast, article ou texte d'immersion d'un thème à un niveau (spec immersion).</summary>
public sealed class ImmersionResource : ContentEntity
{
    public Guid ThemeId { get; set; }

    public Theme? Theme { get; set; }

    public CefrLevel Level { get; set; }

    public ResourceKind Kind { get; set; }

    public required string Title { get; set; }

    public string? Url { get; set; }

    /// <summary>Éditeur ou chaîne (« BBC Learning English »).</summary>
    public string? SourceName { get; set; }

    /// <summary>Résumé en français.</summary>
    public required string Summary { get; set; }

    /// <summary>Transcription ou texte, où l'apprenant clique les mots inconnus.</summary>
    public string? Text { get; set; }

    public int? DurationMinutes { get; set; }

    public ContentStatus Status { get; set; }

    public ContentSource Source { get; set; }
}
