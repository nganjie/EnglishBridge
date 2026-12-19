using EnglishBridge.Entities.Extensions;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Entities.Data;

/// <summary>Mot, expression, bloc de phrase, règle ou dialogue d'un thème à un niveau.</summary>
public sealed class Item : ContentEntity
{
    private string english = string.Empty;

    public Guid ThemeId { get; set; }

    public Theme? Theme { get; set; }

    public CefrLevel Level { get; set; }

    public ItemType Type { get; set; }

    /// <summary>Modifier le texte recalcule <see cref="NormalizedEnglish"/> (règle anti-doublon).</summary>
    public string English
    {
        get => english;
        set
        {
            english = value;
            NormalizedEnglish = TextNormalization.Normalize(value);
        }
    }

    public string NormalizedEnglish { get; private set; } = string.Empty;

    public required string French { get; set; }

    public string? Phonetic { get; set; }

    public string? HumanAudioUrl { get; set; }

    public bool PronunciationCheckNeeded { get; set; }

    /// <summary>Image de Wikimedia Commons (lien direct), avec son crédit (spec images).</summary>
    public string? ImageUrl { get; set; }

    public string? ImageCredit { get; set; }

    public ContentStatus Status { get; set; }

    public ContentSource Source { get; set; }

    public string? Notes { get; set; }

    /// <summary>Au moins un exemple ; stockés en jsonb et remplacés en bloc.</summary>
    public List<BilingualText> Examples { get; set; } = [];
}
