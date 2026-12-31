using EnglishBridge.Models;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Images envoyées par l'administration : vérifiées, enregistrées sous un nom aléatoire, servies telles quelles.</summary>
public interface IMediaService
{
    /// <summary>Enregistre une image JPEG, PNG, WebP ou GIF de 5 Mo au plus ; le type est lu dans le contenu.</summary>
    Task<ApiResponse<MediaDto>> SaveAsync(Stream content, long length, CancellationToken ct);

    /// <summary>Chemin et type d'une image enregistrée, ou null si le nom est inconnu ou invalide.</summary>
    (string Path, string ContentType)? Find(string fileName);
}
