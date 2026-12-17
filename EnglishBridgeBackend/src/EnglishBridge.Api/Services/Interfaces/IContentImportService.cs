using EnglishBridge.Models;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services.Interfaces;

public interface IContentImportService
{
    /// <summary>
    /// Charge un document en une seule écriture. Domaines et thèmes sont retrouvés par leur nom
    /// (créés s'ils manquent) ; un élément ou un mini-cours déjà présent est ignoré et signalé.
    /// Une erreur de validation n'écrit rien (<c>import.invalid</c>, erreurs dans le rapport).
    /// En <paramref name="dryRun"/>, le rapport est calculé sans rien écrire.
    /// </summary>
    Task<ApiResponse<ImportReport>> ImportAsync(ImportDocument document, bool dryRun, CancellationToken ct);
}
