using EnglishBridge.Models;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services.Interfaces;

public interface IExerciseService
{
    /// <summary>Administration et IA : exercices de tous statuts, filtrés.</summary>
    Task<ApiResponse<IReadOnlyList<ExerciseDto>>> ListAsync(ExerciseQuery query, CancellationToken ct);

    Task<ApiResponse<ExerciseDto>> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Énoncé unique par thème, niveau et type ; statut et source suivent l'acteur.</summary>
    Task<ApiResponse<ExerciseDto>> CreateAsync(SaveExerciseRequest request, CancellationToken ct);

    Task<ApiResponse<ExerciseDto>> UpdateAsync(Guid id, SaveExerciseRequest request, CancellationToken ct);

    Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct);
}
