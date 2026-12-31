using EnglishBridge.Models.Content;

namespace EnglishBridge.Entities.Data;

/// <summary>Exercice d'un thème à un niveau, lié à zéro, un ou plusieurs éléments, et parfois à un mini-cours.</summary>
public sealed class Exercise : ContentEntity
{
    public Guid ThemeId { get; set; }

    public Theme? Theme { get; set; }

    public CefrLevel Level { get; set; }

    public ExerciseType Type { get; set; }

    /// <summary>Traduction seulement.</summary>
    public TranslationDirection? Direction { get; set; }

    public required string Prompt { get; set; }

    public string? PromptTranslation { get; set; }

    /// <summary>QCM seulement : propositions affichées.</summary>
    public List<string> Choices { get; set; } = [];

    /// <summary>Réponses acceptées ; la première est celle affichée à la correction.</summary>
    public List<string> Answers { get; set; } = [];

    /// <summary>Explication en français, montrée à la correction.</summary>
    public string? Explanation { get; set; }

    /// <summary>Éléments travaillés (les éléments ne sont jamais supprimés physiquement).</summary>
    public List<Guid> ItemIds { get; set; } = [];

    /// <summary>Mini-cours dont l'exercice est la vérification.</summary>
    public Guid? LessonId { get; set; }

    public ContentStatus Status { get; set; }

    public ContentSource Source { get; set; }

    /// <summary>Image facultative : lien Wikimedia ou image envoyée sur le serveur (<c>/api/media/…</c>).</summary>
    public string? ImageUrl { get; set; }

    /// <summary>Auteur et licence de l'image ; obligatoire avec une image Wikimedia.</summary>
    public string? ImageCredit { get; set; }
}
