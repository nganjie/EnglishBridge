namespace EnglishBridge.Models.Study;

/// <summary>Angle sous lequel un élément est révisé. Seuls Recognize et Produce existent en V1.</summary>
public enum Skill
{
    /// <summary>Anglais → sens.</summary>
    Recognize,

    /// <summary>Français → anglais tapé.</summary>
    Produce,

    /// <summary>Audio → sens (V2).</summary>
    Listen,

    /// <summary>Prononciation (V2).</summary>
    Speak,
}
