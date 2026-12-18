using EnglishBridge.Models.Tests;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Compose les questions d'un test ou d'un mini-quiz (spec quiz-tests, Q2, Q4, Q6). Pur : l'aléa est fourni.</summary>
public interface IQuestionBuilder
{
    /// <summary>
    /// Test de fin de thème : une question par élément (<paramref name="maxQuestions"/> au plus, tirés au hasard),
    /// un exercice lié de préférence à une question générée, puis jusqu'à <paramref name="maxFreeExercises"/>
    /// exercices liés à aucun élément. <paramref name="distractors"/> fournit les mauvaises réponses des QCM.
    /// </summary>
    IReadOnlyList<TestQuestion> BuildThemeTest(
        IReadOnlyList<QuestionItem> items,
        IReadOnlyList<QuestionExercise> exercises,
        IReadOnlyList<QuestionItem> distractors,
        int maxQuestions,
        int maxFreeExercises,
        Random random);

    /// <summary>
    /// Test de niveau ou palier de positionnement : au moins une question par thème des éléments donnés,
    /// puis des éléments tirés au hasard, <paramref name="maxQuestions"/> au plus (spec tests-positionnement-niveau, P3, P7).
    /// </summary>
    IReadOnlyList<TestQuestion> BuildLevelTest(
        IReadOnlyList<QuestionItem> items,
        IReadOnlyList<QuestionExercise> exercises,
        IReadOnlyList<QuestionItem> distractors,
        int maxQuestions,
        int maxFreeExercises,
        Random random);

    /// <summary>Mini-quiz : entre <paramref name="minQuestions"/> et <paramref name="maxQuestions"/> questions sur les éléments du jour.</summary>
    IReadOnlyList<TestQuestion> BuildQuiz(
        IReadOnlyList<QuestionItem> items,
        IReadOnlyList<QuestionExercise> exercises,
        IReadOnlyList<QuestionItem> distractors,
        int minQuestions,
        int maxQuestions,
        Random random);

    /// <summary>Question tirée d'un exercice (mini-cours compris).</summary>
    TestQuestion FromExercise(QuestionExercise exercise, Random random);
}
