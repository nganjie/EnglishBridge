using EnglishBridge.Models;
using EnglishBridge.Models.Mistakes;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Pièges de l'apprenant et erreurs fréquentes pour l'IA (spec faux-amis).</summary>
public interface IMistakeService
{
    /// <summary>Pièges de l'apprenant connecté, les plus fréquents puis les plus récents d'abord.</summary>
    Task<ApiResponse<LearnerMistakesDto>> ListAsync(CancellationToken ct);

    /// <summary>« Compris » : retire un piège ; il revient s'il est refait.</summary>
    Task<ApiResponse> DismissAsync(Guid id, CancellationToken ct);

    /// <summary>Erreurs les plus faites, tous apprenants confondus, sans les identifier.</summary>
    Task<ApiResponse<IReadOnlyList<FrequentMistakeDto>>> FrequentAsync(int? limit, CancellationToken ct);
}
