using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Study;

/// <summary>État d'un élément pour l'apprenant, déduit de la plus faible stabilité de ses cartes (R10).</summary>
public enum ItemProgressState
{
    New,
    Learning,
    Acquired,
    Mastered,
}

public sealed record ItemProgressDto(Guid ItemId, ItemProgressState State);

/// <param name="IsFocus">Vrai si ce thème est le thème choisi par l'apprenant.</param>
/// <param name="FocusLevel">Niveau choisi, si ce thème est le thème choisi.</param>
public sealed record ThemeProgressDto(Guid ThemeId, bool IsFocus, CefrLevel? FocusLevel, IReadOnlyList<ItemProgressDto> Items);

public sealed record SetFocusRequest(Guid ThemeId, CefrLevel? Level);

public sealed record LearningFocusDto(Guid ThemeId, CefrLevel Level);
