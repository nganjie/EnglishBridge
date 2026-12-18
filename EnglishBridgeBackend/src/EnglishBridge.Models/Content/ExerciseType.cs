namespace EnglishBridge.Models.Content;

/// <summary>Format d'un exercice (V1 : spec quiz-tests, Q1).</summary>
public enum ExerciseType
{
    /// <summary>QCM : une ou plusieurs bonnes réponses parmi 3 à 5 choix.</summary>
    MultipleChoice,

    /// <summary>Phrase à compléter : « ___ » marque le trou de l'énoncé.</summary>
    FillBlank,

    /// <summary>Traduction tapée, dans le sens donné par <see cref="TranslationDirection"/>.</summary>
    Translation,

    /// <summary>Mots à remettre dans l'ordre : la première réponse acceptée donne les mots.</summary>
    Reorder,
}

/// <summary>Sens d'un exercice de traduction.</summary>
public enum TranslationDirection
{
    FrToEn,
    EnToFr,
}
