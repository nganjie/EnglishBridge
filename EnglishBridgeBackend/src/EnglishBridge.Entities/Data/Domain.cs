namespace EnglishBridge.Entities.Data;

public sealed class Domain : ContentEntity
{
    public required string Name { get; set; }

    public int Position { get; set; }

    public bool IsActive { get; set; } = true;

    public List<Theme> Themes { get; } = [];
}
