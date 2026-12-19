using EnglishBridge.Models;
using EnglishBridge.Models.Writing;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Dictée et rédaction de l'apprenant connecté (spec dictee-ecriture).</summary>
public interface IWritingService
{
    /// <summary>DE2 : jusqu'à 10 phrases tirées des exemples des éléments déjà vus.</summary>
    Task<ApiResponse<DictationDto>> DictationAsync(CancellationToken ct);

    /// <summary>DE3, DE4 : correction mot à mot ; phrase fausse, carte « écouter » notée « À revoir ».</summary>
    Task<ApiResponse<DictationResultDto>> CheckDictationAsync(CheckDictationRequest request, CancellationToken ct);

    /// <summary>DE5, DE9 : sujets du niveau, disponibilité de la correction et corrections restantes.</summary>
    Task<ApiResponse<WritingOptionsDto>> OptionsAsync(CancellationToken ct);

    /// <summary>DE6, DE7 : correction par l'IA ; erreurs sur un élément du contenu renvoyées en révision.</summary>
    Task<ApiResponse<WritingDto>> SubmitAsync(SubmitWritingRequest request, CancellationToken ct);

    /// <summary>DE8 : rédactions corrigées, les plus récentes d'abord.</summary>
    Task<ApiResponse<IReadOnlyList<WritingSummaryDto>>> HistoryAsync(CancellationToken ct);

    Task<ApiResponse<WritingDto>> GetAsync(Guid id, CancellationToken ct);
}
