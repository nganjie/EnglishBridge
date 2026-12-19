using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Export;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Exports lisibles (spec export).</summary>
public interface IExportService
{
    /// <summary>Tout le contenu validé, au format de l'import, pour le recharger ailleurs (EX1 à EX3).</summary>
    Task<ApiResponse<ImportDocument>> ExportContentAsync(CancellationToken ct);

    /// <summary>Les données de l'apprenant connecté (EX4).</summary>
    Task<ApiResponse<LearnerExport>> ExportLearnerAsync(CancellationToken ct);
}
