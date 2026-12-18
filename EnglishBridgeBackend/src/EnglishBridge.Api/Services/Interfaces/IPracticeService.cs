using EnglishBridge.Models;
using EnglishBridge.Models.Study;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Révision à la demande de l'apprenant connecté (spec revision-a-la-demande).</summary>
public interface IPracticeService
{
    /// <summary>Thèmes et niveaux commencés, nombre d'erreurs récentes.</summary>
    Task<ApiResponse<PracticeOptionsDto>> GetOptionsAsync(CancellationToken ct);

    /// <summary>Séance d'au plus <c>Learning:PracticeCards</c> cartes déjà vues.</summary>
    Task<ApiResponse<PracticeSessionDto>> StartAsync(StartPracticeRequest request, CancellationToken ct);

    /// <summary>Note une carte de séance avec FSRS, même si elle n'est pas due, hors quota du jour.</summary>
    Task<ApiResponse<PracticeAnswerDto>> AnswerAsync(Guid cardId, AnswerCardRequest request, CancellationToken ct);
}
