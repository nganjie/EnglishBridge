using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Tests;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Passages de l'apprenant connecté : test de fin de thème (spec quiz-tests, Q5 à Q10) et mini-quiz (Q4).</summary>
public interface ITestService
{
    Task<ApiResponse<ThemeTestStatusDto>> GetThemeStatusAsync(Guid themeId, CefrLevel? level, CancellationToken ct);

    /// <summary>Reprend le passage en cours, ou en compose un nouveau si le test est ouvert.</summary>
    Task<ApiResponse<TestAttemptDto>> StartThemeTestAsync(Guid themeId, StartThemeTestRequest request, CancellationToken ct);

    Task<ApiResponse<TestAttemptDto>> GetAsync(Guid attemptId, CancellationToken ct);

    /// <summary>Tests de fin de thème terminés de l'apprenant, du plus récent au plus ancien.</summary>
    Task<ApiResponse<PaginatedResponse<TestHistoryEntryDto>>> GetHistoryAsync(int offset, int limit, CancellationToken ct);

    Task<ApiResponse<AnswerQuestionDto>> AnswerAsync(Guid attemptId, int index, AnswerQuestionRequest request, CancellationToken ct);

    /// <summary>Note, correction ; à un test, les éléments ratés repartent en révision (Q9).</summary>
    Task<ApiResponse<TestAttemptDto>> FinishAsync(Guid attemptId, CancellationToken ct);

    /// <summary>Mini-quiz du jour : reprend celui en cours, ou le compose sur les éléments vus ou révisés aujourd'hui.</summary>
    Task<ApiResponse<TestAttemptDto>> StartQuizAsync(string? timeZone, CancellationToken ct);

    /// <summary>Mini-quiz passé : il n'est plus proposé aujourd'hui.</summary>
    Task<ApiResponse> SkipQuizAsync(string? timeZone, CancellationToken ct);

    /// <summary>Exercices de vérification validés d'un mini-cours validé.</summary>
    Task<ApiResponse<IReadOnlyList<LessonExerciseDto>>> GetLessonExercisesAsync(Guid lessonId, CancellationToken ct);

    /// <summary>Corrige une réponse à un exercice validé, sans rien enregistrer.</summary>
    Task<ApiResponse<CheckExerciseDto>> CheckExerciseAsync(Guid exerciseId, CheckExerciseRequest request, CancellationToken ct);
}
