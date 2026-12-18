namespace EnglishBridge.Entities.Data;

public sealed class Theme : ContentEntity
{
    public Guid DomainId { get; set; }

    public Domain? Domain { get; set; }

    public required string Name { get; set; }

    public string? Description { get; set; }

    /// <summary>Ordre dans le domaine, qui donne l'ordre du parcours.</summary>
    public int Position { get; set; }

    public bool IsActive { get; set; } = true;

    public List<Item> Items { get; } = [];

    public List<Lesson> Lessons { get; } = [];

    public List<Exercise> Exercises { get; } = [];
}
