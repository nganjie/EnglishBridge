using EnglishBridge.Models.Content;

namespace EnglishBridge.Entities.Data;

/// <summary>Thème et niveau choisis par l'apprenant (« Apprendre ce niveau ») ; une ligne au plus par apprenant.</summary>
public sealed class LearningFocus
{
    public Guid UserId { get; init; }

    public Guid ThemeId { get; set; }

    public CefrLevel Level { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
