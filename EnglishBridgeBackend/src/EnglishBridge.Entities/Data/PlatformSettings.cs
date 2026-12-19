namespace EnglishBridge.Entities.Data;

/// <summary>Réglages de la plateforme modifiables depuis l'administration : une seule ligne (<see cref="SingletonId"/>).</summary>
public sealed class PlatformSettings
{
    public const int SingletonId = 1;

    public int Id { get; init; } = SingletonId;

    /// <summary>L'IA peut appeler l'API (spec acces-ia, IA1).</summary>
    public bool AiAccessEnabled { get; set; } = true;

    public DateTimeOffset UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }
}
