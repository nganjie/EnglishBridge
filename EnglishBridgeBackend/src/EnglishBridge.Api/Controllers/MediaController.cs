using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace EnglishBridge.Api.Controllers;

/// <summary>Images envoyées sur le serveur (spec images-cours-exercices) : envoi par un admin, lecture publique.</summary>
[ApiController]
public sealed class MediaController(IMediaService mediaService) : ControllerBase
{
    [HttpPost("api/admin/media")]
    [Authorize(Policy = AuthPolicies.Admin)]
    [RequestSizeLimit(MediaService.MaxBytes + 64 * 1024)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            return ApiResponse<MediaDto>.Fail(MediaErrorCodes.InvalidFile).ToActionResult();
        }

        await using var content = file.OpenReadStream();
        return (await mediaService.SaveAsync(content, file.Length, ct)).ToActionResult();
    }

    /// <summary>Nom aléatoire et contenu jamais modifié : mise en cache d'un an.</summary>
    [HttpGet("api/media/{fileName}")]
    [AllowAnonymous]
    public IActionResult Get(string fileName)
    {
        if (mediaService.Find(fileName) is not { } media)
        {
            return NotFound();
        }

        Response.Headers[HeaderNames.CacheControl] = "public, max-age=31536000, immutable";
        Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        return PhysicalFile(media.Path, media.ContentType);
    }
}
