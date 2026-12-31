namespace EnglishBridge.Models.Content;

/// <summary>Image envoyée sur le serveur : son adresse, à mettre dans <c>image_url</c>.</summary>
public sealed record MediaDto(string Url);

/// <summary>Codes d'erreur de l'envoi d'images.</summary>
public static class MediaErrorCodes
{
    /// <summary>Fichier absent, vide ou qui n'est pas une image JPEG, PNG, WebP ou GIF.</summary>
    public const string InvalidFile = "media.invalid_file";

    /// <summary>Image de plus de 5 Mo.</summary>
    public const string TooLarge = "media.too_large";
}
