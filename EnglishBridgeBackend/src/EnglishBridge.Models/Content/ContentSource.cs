namespace EnglishBridge.Models.Content;

/// <summary>Origine d'un contenu, fixée par le service d'après l'acteur, jamais par l'appelant.</summary>
public enum ContentSource
{
    Manual,
    Ai,
    Immersion,
}
