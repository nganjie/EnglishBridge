using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Tests;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Passages de l'apprenant connecté : test de fin de thème (spec quiz-tests, Q5 à Q10) et mini-quiz (Q4).</summary>
public interface ITestService
{
    Task<ApiResponse<ThemeTestStatusDto>> GetThemeStatusAsync(Guid themeId, CefrLevel? level, CancellationToken ct);

    /// <summary>Reprend le passage en cours, ou en compose un nouveau si le test est ouvert.</summary>
    Task<ApiResponse<TestAttemptDto>> StartThemeTestAsync(Guid themeId, StartThemeTestRequest request, CancellationToken ct);

    Task<ApiResponse<TestAttemptDto>> GetAsync(Guid attemptId, CancellationToken ct);

    Task<ApiResponse<AnswerQuestionDto>> AnswerAsync(Guid attemptId, int index, AnswerQuestionRequest request, CancellationToken ct);

    /// <summary>Note, correction ; à un test, les éléments ratés repartent en révision (Q9).</summary>
    Task<ApiResponse<TestAttemptDto>> FinishAsync(Guid attemptId, CancellationToken ct);
}
