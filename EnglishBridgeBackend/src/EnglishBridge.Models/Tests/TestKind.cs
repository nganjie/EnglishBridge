namespace EnglishBridge.Models.Tests;

/// <summary>Nature d'un passage de test.</summary>
public enum TestKind
{
    /// <summary>Mini-quiz de fin de session.</summary>
    SessionQuiz,

    /// <summary>Test de fin de thème, à un niveau.</summary>
    ThemeEnd,

    /// <summary>Test de positionnement (prévu pour la suite).</summary>
    Placement,

    /// <summary>Test de niveau (prévu pour la suite).</summary>
    Level,
}

/// <summary>Forme de réponse attendue d'une question.</summary>
public enum QuestionFormat
{
    /// <summary>Un choix parmi plusieurs.</summary>
    Choice,

    /// <summary>Réponse tapée (traduction, « comment dit-on », phrase à compléter).</summary>
    Typed,

    /// <summary>Mots à remettre dans l'ordre.</summary>
    Reorder,
}
