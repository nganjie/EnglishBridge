using System.Text.Json.Serialization;

namespace EnglishBridge.Models;

/// <summary>
/// Enveloppe commune de toutes les réponses de l'API. Un refus métier porte un
/// <see cref="ErrorCode"/> stable (ex. « content.duplicate ») et, si besoin, des
/// <see cref="Details"/> structurés : c'est l'interface qui compose le texte affiché.
/// </summary>
public class ApiResponse
{
    public bool Success { get; init; }

    public string? ErrorCode { get; init; }

    /// <summary>Message technique, destiné au débogage et jamais affiché tel quel.</summary>
    public string? Error { get; init; }

    public string? Message { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Details { get; init; }

    public static ApiResponse Ok(string? message = null)
        => new() { Success = true, Message = message };

    public static ApiResponse Fail(string errorCode, string? error = null, object? details = null)
        => new() { Success = false, ErrorCode = errorCode, Error = error, Details = details };
}

/// <summary>Réponse portant une donnée. En cas de refus, <see cref="Data"/> peut
/// contenir l'élément en cause (par exemple l'élément existant lors d'un doublon).</summary>
public sealed class ApiResponse<T> : ApiResponse
{
    public T? Data { get; init; }

    public static ApiResponse<T> Ok(T data, string? message = null)
        => new() { Success = true, Data = data, Message = message };

    public static ApiResponse<T> Fail(string errorCode, string? error = null, object? details = null, T? data = default)
        => new() { Success = false, ErrorCode = errorCode, Error = error, Details = details, Data = data };
}
