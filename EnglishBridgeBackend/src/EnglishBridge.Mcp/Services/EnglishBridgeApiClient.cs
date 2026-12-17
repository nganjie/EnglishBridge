using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Mcp.Services.Interfaces;
using EnglishBridge.Models;

namespace EnglishBridge.Mcp.Services;

/// <summary>Client typé de l'API ; l'adresse et l'en-tête Bearer sont posés à l'enregistrement.</summary>
public sealed class EnglishBridgeApiClient(HttpClient http) : IEnglishBridgeApiClient
{
    public Task<JsonElement> GetAsync(string path, CancellationToken ct)
        => SendAsync(HttpMethod.Get, path, null, ct);

    public Task<JsonElement> PostAsync(string path, object? body, CancellationToken ct)
        => SendAsync(HttpMethod.Post, path, body, ct);

    public Task<JsonElement> PutAsync(string path, object? body, CancellationToken ct)
        => SendAsync(HttpMethod.Put, path, body, ct);

    public Task<JsonElement> DeleteAsync(string path, CancellationToken ct)
        => SendAsync(HttpMethod.Delete, path, null, ct);

    private async Task<JsonElement> SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path.TrimStart('/'));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: JsonDefaults.Options);
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw Unavailable(ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw Unavailable(ex);
        }

        using (response)
        {
            JsonElement envelope;
            try
            {
                envelope = (await response.Content.ReadFromJsonAsync<JsonElement>(JsonDefaults.Options, ct)).Clone();
            }
            catch (JsonException ex)
            {
                throw Unavailable(ex);
            }

            if (envelope.ValueKind == JsonValueKind.Object
                && envelope.TryGetProperty("success", out var success)
                && success.ValueKind == JsonValueKind.True)
            {
                return envelope.TryGetProperty("data", out var data) ? data : default;
            }

            var code = envelope.ValueKind == JsonValueKind.Object && envelope.TryGetProperty("error_code", out var c) && c.ValueKind == JsonValueKind.String
                ? c.GetString()!
                : ApiCallException.UnavailableCode;

            // Le message est l'enveloppe complète : code, champs en erreur et, pour un doublon, l'élément existant.
            throw new ApiCallException(code, $"API refused the request ({(int)response.StatusCode}): {envelope.GetRawText()}");
        }
    }

    private static ApiCallException Unavailable(Exception inner)
        => new(ApiCallException.UnavailableCode, "EnglishBridge API is unavailable. Try again later.", inner);
}
