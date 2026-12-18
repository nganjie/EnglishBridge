namespace EnglishBridge.Api.Extensions;

/// <summary>Réglages des tests et du mini-quiz (section « Tests », spec quiz-tests).</summary>
public sealed class TestsOptions
{
    public const string SectionName = "Tests";

    /// <summary>Pourcentage de bonnes réponses pour réussir un test (Q8).</summary>
    public int PassScore { get; set; } = 80;

    /// <summary>Pourcentage d'éléments acquis ou maîtrisés pour qu'un thème réussi soit validé (Q8).</summary>
    public int AcquiredShare { get; set; } = 80;

    /// <summary>Questions sur les éléments d'un test de fin de thème, au plus (Q6).</summary>
    public int MaxQuestions { get; set; } = 20;

    /// <summary>Exercices non liés à un élément ajoutés au test, au plus (Q6).</summary>
    public int MaxFreeExercises { get; set; } = 5;

    /// <summary>Éléments vus ou révisés dans la journée pour proposer le mini-quiz (Q4).</summary>
    public int QuizMinItems { get; set; } = 3;

    public int QuizMinQuestions { get; set; } = 5;

    public int QuizMaxQuestions { get; set; } = 8;
}
