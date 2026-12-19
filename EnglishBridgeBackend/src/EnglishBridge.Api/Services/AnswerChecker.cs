using System.Globalization;
using System.Text;
using EnglishBridge.Api.Services.Interfaces;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Ignore la casse, les accents, la ponctuation, les espaces en trop et les apostrophes typographiques ;
/// développe les formes contractées (I'm = I am) ; rend facultatif l'article ou le « to » devant un mot seul.
/// </summary>
public sealed class AnswerChecker : IAnswerChecker
{
    private static readonly Dictionary<string, string> Irregular = new(StringComparer.Ordinal)
    {
        ["won't"] = "will not",
        ["can't"] = "can not",
        ["cannot"] = "can not",
        ["shan't"] = "shall not",
        ["let's"] = "let us",
    };

    private static readonly Dictionary<string, string> Suffixes = new(StringComparer.Ordinal)
    {
        ["n't"] = " not",
        ["'re"] = " are",
        ["'m"] = " am",
        ["'ll"] = " will",
        ["'ve"] = " have",
        ["'d"] = " would",
    };

    // « 's » ne vaut « is » qu'après ces mots : ailleurs, c'est un possessif (John's car).
    private static readonly HashSet<string> IsContractions =
        ["he", "she", "it", "that", "what", "there", "here", "where", "who", "how"];

    private static readonly HashSet<string> OptionalLeadingWords = ["a", "an", "the", "to"];

    public bool IsCorrect(string answer, string expected)
    {
        var given = Normalize(answer);
        if (given.Length == 0)
        {
            return false;
        }

        return expected.Split('/')
            .Select(Normalize)
            .Where(form => form.Length > 0)
            .Any(form => form == given || WithoutLeadingWord(form) == WithoutLeadingWord(given));
    }

    /// <summary>Retire l'article ou « to » initial, seulement devant un mot seul (an apple, to eat).</summary>
    private static string WithoutLeadingWord(string text)
    {
        var words = text.Split(' ');
        return words.Length == 2 && OptionalLeadingWords.Contains(words[0]) ? words[1] : text;
    }

    /// <summary>Forme comparée d'un texte : minuscules, sans accents ni ponctuation, contractions développées.</summary>
    public static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (c is '\'' or '’' or '‘' or 'ʼ' or '`')
            {
                builder.Append('\'');
            }
            else if (char.IsLetterOrDigit(c))
            {
                builder.Append(char.ToLowerInvariant(c));
            }
            else
            {
                builder.Append(' ');
            }
        }

        var words = builder.ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Trim('\''))
            .Where(w => w.Length > 0)
            .Select(Expand);
        return string.Join(' ', string.Join(' ', words).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static string Expand(string word)
    {
        if (Irregular.TryGetValue(word, out var irregular))
        {
            return irregular;
        }

        foreach (var (suffix, replacement) in Suffixes)
        {
            if (word.Length > suffix.Length && word.EndsWith(suffix, StringComparison.Ordinal))
            {
                return word[..^suffix.Length] + replacement;
            }
        }

        if (word.EndsWith("'s", StringComparison.Ordinal) && IsContractions.Contains(word[..^2]))
        {
            return word[..^2] + " is";
        }

        return word;
    }
}
