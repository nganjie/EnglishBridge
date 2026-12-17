using System.Text.Json;

namespace EnglishBridge.Mcp.Services.Interfaces;

/// <summary>
/// Appels de l'API au nom de l'IA (jeton Bearer). Renvoie la donnée (<c>data</c>) de l'enveloppe ;
/// un refus ou une API injoignable lève <see cref="ApiCallException"/>. Corps et réponses en snake_case.
/// </summary>
public interface IEnglishBridgeApiClient
{
    Task<JsonElement> GetAsync(string path, CancellationToken ct);

    Task<JsonElement> PostAsync(string path, object? body, CancellationToken ct);

    Task<JsonElement> PutAsync(string path, object? body, CancellationToken ct);

    Task<JsonElement> DeleteAsync(string path, CancellationToken ct);
}
