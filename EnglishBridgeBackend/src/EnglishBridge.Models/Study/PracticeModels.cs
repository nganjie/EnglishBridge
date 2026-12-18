using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Study;

/// <summary>Ce qu'on révise à la demande (spec revision-a-la-demande, A1).</summary>
public enum PracticeScope
{
    /// <summary>Un thème à un niveau.</summary>
    Theme,

    /// <summary>Un niveau, tous thèmes confondus.</summary>
    Level,

    /// <summary>Cartes dont la dernière réponse, récente, était « À revoir ».</summary>
    Mistakes,
}

/// <summary>Choix proposés : seulement ce que l'apprenant a déjà commencé.</summary>
public sealed record PracticeOptionsDto(IReadOnlyList<PracticeThemeDto> Themes, IReadOnlyList<PracticeLevelDto> Levels, int Mistakes);

/// <param name="Items">Éléments déjà vus du thème à ce niveau.</param>
public sealed record PracticeThemeDto(Guid ThemeId, string ThemeName, string DomainName, CefrLevel Level, int Items);

/// <param name="Items">Éléments déjà vus à ce niveau.</param>
public sealed record PracticeLevelDto(CefrLevel Level, int Items);

/// <summary><see cref="ThemeId"/> et <see cref="Level"/> pour un thème ; <see cref="Level"/> pour un niveau.</summary>
public sealed record StartPracticeRequest(PracticeScope? Scope, Guid? ThemeId, CefrLevel? Level);

/// <summary>Cartes de la séance, les plus fragiles (ou les erreurs les plus récentes) d'abord.</summary>
public sealed record PracticeSessionDto(IReadOnlyList<PracticeCardDto> Cards);

public sealed record PracticeCardDto(StudyItemDto Item, StudyCardDto Card);

/// <summary>Nouvel état de la carte après la réponse.</summary>
public sealed record PracticeAnswerDto(CardState State, DateTimeOffset Due);
