namespace EnglishBridge.Api.Services;

/// <summary>Motifs LIKE / ILIKE de PostgreSQL construits à partir d'un texte saisi.</summary>
internal static class TextMatching
{
    public const string EscapeCharacter = "\\";

    /// <summary>Le texte est pris littéralement : « % », « _ » et « \ » perdent leur sens de joker.</summary>
    public static string Literal(string text)
        => text.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

    public static string Contains(string text) => $"%{Literal(text)}%";
}
