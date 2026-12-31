using System.Text.RegularExpressions;
using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

/// <inheritdoc />
public sealed partial class MediaService(IOptions<MediaOptions> options, IHostEnvironment environment) : IMediaService
{
    public const long MaxBytes = 5 * 1024 * 1024;

    /// <summary>Début des adresses des images envoyées : l'interface y ajoute l'hôte de l'API.</summary>
    public const string UrlPrefix = "/api/media/";

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.Ordinal)
    {
        [".jpg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".gif"] = "image/gif",
    };

    private string Folder => Path.GetFullPath(options.Value.Path, environment.ContentRootPath);

    [GeneratedRegex("^[0-9a-f]{32}\\.(jpg|png|webp|gif)$")]
    private static partial Regex FileNamePattern();

    /// <summary>Vrai pour l'adresse d'une image envoyée sur le serveur (format seulement).</summary>
    public static bool IsMediaUrl(string url)
        => url.StartsWith(UrlPrefix, StringComparison.Ordinal) && FileNamePattern().IsMatch(url[UrlPrefix.Length..]);

    public async Task<ApiResponse<MediaDto>> SaveAsync(Stream content, long length, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (length > MaxBytes)
        {
            return ApiResponse<MediaDto>.Fail(MediaErrorCodes.TooLarge);
        }

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        if (buffer.Length > MaxBytes)
        {
            return ApiResponse<MediaDto>.Fail(MediaErrorCodes.TooLarge);
        }

        var extension = Sniff(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        if (extension is null)
        {
            return ApiResponse<MediaDto>.Fail(MediaErrorCodes.InvalidFile);
        }

        Directory.CreateDirectory(Folder);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        buffer.Position = 0;
        await using (var file = new FileStream(Path.Combine(Folder, fileName), FileMode.CreateNew, FileAccess.Write))
        {
            await buffer.CopyToAsync(file, ct);
        }

        return ApiResponse<MediaDto>.Ok(new MediaDto(UrlPrefix + fileName));
    }

    public (string Path, string ContentType)? Find(string fileName)
    {
        if (!FileNamePattern().IsMatch(fileName))
        {
            return null;
        }

        var path = Path.Combine(Folder, fileName);
        return File.Exists(path) ? (path, ContentTypes[Path.GetExtension(fileName)]) : null;
    }

    /// <summary>Type d'image d'après les premiers octets (le nom et le type annoncés ne sont pas crus).</summary>
    private static string? Sniff(ReadOnlySpan<byte> data)
    {
        if (data.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return ".jpg";
        }

        if (data.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return ".png";
        }

        if (data.StartsWith("GIF87a"u8) || data.StartsWith("GIF89a"u8))
        {
            return ".gif";
        }

        return data.Length >= 12 && data.StartsWith("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8) ? ".webp" : null;
    }
}
