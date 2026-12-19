namespace EnglishBridge.Entities.Data;

/// <summary>Réglages de la plateforme modifiables depuis l'administration : une seule ligne (<see cref="SingletonId"/>).</summary>
public sealed class PlatformSettings
{
    public const int SingletonId = 1;

    public int Id { get; init; } = SingletonId;

    /// <summary>L'IA peut appeler l'API (spec acces-ia, IA1).</summary>
    public bool AiAccessEnabled { get; set; } = true;

    /// <summary>Réglages de la plateforme (spec reglages-plateforme) : absents, la configuration du serveur s'applique.</summary>
    public int? NewItemsPerDay { get; set; }

    public int? MaxReviewsPerDay { get; set; }

    /// <summary>Accent de lecture par défaut, « en-GB » ou « en-US », tant que l'apprenant n'en a pas choisi.</summary>
    public string? DefaultAccent { get; set; }

    public int? DailyCorrections { get; set; }

    public int? DailyConversationMessages { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }
}
