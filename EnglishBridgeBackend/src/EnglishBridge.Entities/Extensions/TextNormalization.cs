using System.Globalization;
using System.Text;

namespace EnglishBridge.Entities.Extensions;

/// <summary>
/// Forme de comparaison d'un texte anglais pour la règle anti-doublon : NFC, minuscules,
/// apostrophes typographiques unifiées (et conservées : « it's » ≠ « its »), tirets et barres
/// changés en espaces, autre ponctuation retirée, espaces réduits.
/// </summary>
public static class TextNormalization
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(text.Length);
        var pendingSpace = false;

        foreach (var c in text.Normalize(NormalizationForm.FormC))
        {
            char? kept = c switch
            {
                '\'' or '’' or '‘' or 'ʼ' or '`' or '´' => '\'',
                _ when char.IsLetterOrDigit(c) => char.ToLower(c, CultureInfo.InvariantCulture),
                _ => null,
            };

            if (kept is null)
            {
                if (char.IsWhiteSpace(c) || c is '-' or '–' or '—' or '/')
                {
                    pendingSpace = builder.Length > 0;
                }

                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(kept.Value);
        }

        return builder.ToString();
    }
}
