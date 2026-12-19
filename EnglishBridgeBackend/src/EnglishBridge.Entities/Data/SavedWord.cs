namespace EnglishBridge.Entities.Data;

/// <summary>Mot cliqué par un apprenant dans une ressource d'immersion, avec sa phrase (spec immersion, IM5).</summary>
public sealed class SavedWord : EntityBase
{
    public Guid UserId { get; init; }

    public required string Word { get; set; }

    public required string NormalizedWord { get; init; }

    public required string Sentence { get; set; }

    public Guid? ResourceId { get; set; }

    /// <summary>Élément trouvé pour ce mot ; ses cartes sont dans les révisions de l'apprenant.</summary>
    public Guid? ItemId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
