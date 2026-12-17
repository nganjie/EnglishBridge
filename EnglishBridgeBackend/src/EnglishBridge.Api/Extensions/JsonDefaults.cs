using System.Text.Json;
using System.Text.Json.Serialization;

namespace EnglishBridge.Api.Extensions;

/// <summary>Format JSON unique de l'API : snake_case et énumérations en chaînes (docs/BACKEND.md).</summary>
public static class JsonDefaults
{
    public static void Apply(JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        options.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
    }
}
