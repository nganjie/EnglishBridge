namespace EnglishBridge.Models.Study;

/// <summary>Angle sous lequel un élément est révisé. Speak viendra avec la prononciation.</summary>
public enum Skill
{
    /// <summary>Anglais → sens.</summary>
    Recognize,

    /// <summary>Français → anglais tapé.</summary>
    Produce,

    /// <summary>Audio → anglais tapé (spec revision-a-la-demande, A5).</summary>
    Listen,

    /// <summary>Prononciation (à venir).</summary>
    Speak,
}
