namespace EnglishBridge.Entities.Data;

/// <summary>Mini-cours déjà présenté à l'apprenant par la session : il n'est plus présenté automatiquement.</summary>
public sealed class LessonView
{
    public Guid UserId { get; init; }

    public Guid LessonId { get; init; }

    public DateTimeOffset SeenAt { get; init; }
}
