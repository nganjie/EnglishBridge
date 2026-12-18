using EnglishBridge.Models.Study;

namespace EnglishBridge.Entities.Data;

/// <summary>Une réponse à une carte. Historique immuable.</summary>
public sealed class ReviewLog : EntityBase
{
    public Guid CardId { get; init; }

    public ReviewRating Rating { get; init; }

    public DateTimeOffset ReviewedAt { get; init; }

    public int? DurationMs { get; init; }

    public CardState StateBefore { get; init; }

    public double StabilityAfter { get; init; }

    public double DifficultyAfter { get; init; }

    public DateTimeOffset DueAfter { get; init; }

    public ReviewOrigin Origin { get; init; } = ReviewOrigin.Session;
}
