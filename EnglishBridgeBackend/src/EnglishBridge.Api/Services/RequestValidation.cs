using EnglishBridge.Models;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Collecte les champs invalides d'une requête ; un seul refus « validation.invalid »
/// les renvoie tous, champ → code (docs/BACKEND.md).
/// </summary>
internal sealed class RequestValidation
{
    public const int NameMaxLength = 100;
    public const int TextMaxLength = 500;
    public const int LongTextMaxLength = 10_000;

    public const int CreditMaxLength = 200;

    private const string WikimediaUploadHost = "upload.wikimedia.org";

    private static readonly HashSet<string> ImageExtensions =
        new([".jpg", ".jpeg", ".png", ".webp", ".gif", ".svg"], StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> AudioExtensions =
        new([".ogg", ".oga", ".mp3", ".wav", ".flac"], StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, string> errors = new(StringComparer.Ordinal);

    public bool IsValid => errors.Count == 0;

    public IReadOnlyDictionary<string, string> Errors => errors;

    public RequestValidation Required(string field, string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.TryAdd(field, FieldErrorCodes.Required);
        }
        else if (value.Trim().Length > maxLength)
        {
            errors.TryAdd(field, FieldErrorCodes.TooLong);
        }

        return this;
    }

    public RequestValidation Optional(string field, string? value, int maxLength)
    {
        if (value is not null && value.Trim().Length > maxLength)
        {
            errors.TryAdd(field, FieldErrorCodes.TooLong);
        }

        return this;
    }

    public RequestValidation Present<T>(string field, T? value)
        where T : struct
    {
        if (value is null)
        {
            errors.TryAdd(field, FieldErrorCodes.Required);
        }

        return this;
    }

    public RequestValidation Defined<TEnum>(string field, TEnum? value)
        where TEnum : struct, Enum
    {
        if (value is null)
        {
            errors.TryAdd(field, FieldErrorCodes.Required);
        }
        else if (!Enum.IsDefined(value.Value))
        {
            errors.TryAdd(field, FieldErrorCodes.Invalid);
        }

        return this;
    }

    /// <summary>Paires anglais / français : chaque côté obligatoire. <paramref name="atLeastOne"/> exige une paire.</summary>
    public RequestValidation BilingualList(string field, IReadOnlyList<BilingualText>? values, bool atLeastOne)
    {
        if (values is null || values.Count == 0)
        {
            if (atLeastOne)
            {
                errors.TryAdd(field, FieldErrorCodes.Required);
            }

            return this;
        }

        for (var i = 0; i < values.Count; i++)
        {
            Required($"{field}[{i}].english", values[i]?.English, TextMaxLength);
            Required($"{field}[{i}].french", values[i]?.French, TextMaxLength);
        }

        return this;
    }

    /// <summary>
    /// Lien facultatif vers un enregistrement de Wikimedia Commons : HTTPS, hôte
    /// <c>upload.wikimedia.org</c>, extension audio. Aucun autre hôte n'est joué par l'interface.
    /// </summary>
    public RequestValidation WikimediaAudio(string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return this;
        }

        var trimmed = value.Trim();
        var valid = trimmed.Length <= TextMaxLength
            && Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && uri.IsDefaultPort
            && string.Equals(uri.Host, WikimediaUploadHost, StringComparison.OrdinalIgnoreCase)
            && AudioExtensions.Contains(Path.GetExtension(uri.AbsolutePath));
        if (!valid)
        {
            errors.TryAdd(field, FieldErrorCodes.Invalid);
        }

        return this;
    }

    /// <summary>
    /// Image facultative de Wikimedia Commons : HTTPS, hôte <c>upload.wikimedia.org</c>, extension d'image ; son crédit
    /// (auteur et licence) est alors obligatoire (spec images, IM1).
    /// </summary>
    /// <summary>
    /// Image facultative (spec images, images-cours-exercices) : lien direct vers upload.wikimedia.org, avec un crédit
    /// obligatoire (licences Creative Commons), ou image envoyée sur le serveur (<c>/api/media/…</c>), crédit facultatif.
    /// </summary>
    public RequestValidation Image(string urlField, string creditField, string? url, string? credit)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return this;
        }

        var trimmed = url.Trim();
        if (MediaService.IsMediaUrl(trimmed))
        {
            return Optional(creditField, credit, CreditMaxLength);
        }

        var valid = trimmed.Length <= TextMaxLength
            && Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && uri.IsDefaultPort
            && string.Equals(uri.Host, WikimediaUploadHost, StringComparison.OrdinalIgnoreCase)
            && ImageExtensions.Contains(Path.GetExtension(uri.AbsolutePath));
        if (!valid)
        {
            errors.TryAdd(urlField, FieldErrorCodes.Invalid);
        }

        return Required(creditField, credit, CreditMaxLength);
    }

    /// <summary>Image et crédit nettoyés ; sans image, le crédit est effacé.</summary>
    public static (string? Url, string? Credit) CleanImage(string? url, string? credit)
    {
        var cleanUrl = CleanOptional(url);
        return (cleanUrl, cleanUrl is null ? null : CleanOptional(credit));
    }

    public RequestValidation Add(string field, string code)
    {
        errors.TryAdd(field, code);
        return this;
    }

    public ApiResponse<T> ToFailure<T>()
        => ApiResponse<T>.Fail(ContentErrorCodes.ValidationInvalid, details: errors);

    public ApiResponse ToFailure()
        => ApiResponse.Fail(ContentErrorCodes.ValidationInvalid, details: errors);

    public static string Clean(string value) => value.Trim();

    public static string? CleanOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static List<BilingualText> Clean(IReadOnlyList<BilingualText>? values)
        => values?.Select(v => new BilingualText(v.English.Trim(), v.French.Trim())).ToList() ?? [];
}
