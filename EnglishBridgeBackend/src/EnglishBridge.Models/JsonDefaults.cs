using System.Text.Json;
using System.Text.Json.Serialization;

namespace EnglishBridge.Models;

/// <summary>
/// Format JSON unique du contrat : snake_case et énumérations en chaînes (docs/BACKEND.md).
/// Partagé par l'API et le serveur MCP, qui doivent écrire et lire exactement le même JSON.
/// </summary>
public static class JsonDefaults
{
    /// <summary>Options prêtes à l'emploi, figées.</summary>
    public static JsonSerializerOptions Options { get; } = Create();

    public static void Apply(JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        options.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
    }

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Apply(options);
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
