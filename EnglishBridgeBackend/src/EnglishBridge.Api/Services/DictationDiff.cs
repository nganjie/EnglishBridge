using EnglishBridge.Models.Writing;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Correction mot à mot d'une dictée (spec dictee-ecriture, DE3). Juste si la phrase entière correspond avec la
/// tolérance de « produire » ; sinon, plus longue sous-suite commune des mots normalisés pour surligner
/// les mots manquants et en trop. Pur.
/// </summary>
public static class DictationDiff
{
    public static (bool Correct, IReadOnlyList<DictationWordDto> Expected, IReadOnlyList<DictationWordDto> Given) Compare(string sentence, string? answer)
    {
        var expected = Words(sentence);
        var given = Words(answer ?? string.Empty);
        var correct = given.Count > 0 && AnswerChecker.Normalize(sentence) == AnswerChecker.Normalize(answer ?? string.Empty);
        if (correct)
        {
            return (true, expected.Select(w => new DictationWordDto(w.Text, DictationWordStatus.Ok)).ToList(), given.Select(w => new DictationWordDto(w.Text, DictationWordStatus.Ok)).ToList());
        }

        var (expectedMatched, givenMatched) = Matches(expected.Select(w => w.Key).ToList(), given.Select(w => w.Key).ToList());
        return (
            false,
            expected.Select((w, i) => new DictationWordDto(w.Text, expectedMatched[i] ? DictationWordStatus.Ok : DictationWordStatus.Missing)).ToList(),
            given.Select((w, i) => new DictationWordDto(w.Text, givenMatched[i] ? DictationWordStatus.Ok : DictationWordStatus.Extra)).ToList());
    }

    /// <summary>Mots affichés, avec leur forme comparée ; les signes isolés (« - ») sont écartés.</summary>
    private static List<(string Text, string Key)> Words(string text)
        => text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => (Text: w, Key: AnswerChecker.Normalize(w)))
            .Where(w => w.Key.Length > 0)
            .ToList();

    private static (bool[] Expected, bool[] Given) Matches(List<string> a, List<string> b)
    {
        var lengths = new int[a.Count + 1, b.Count + 1];
        for (var i = a.Count - 1; i >= 0; i--)
        {
            for (var j = b.Count - 1; j >= 0; j--)
            {
                lengths[i, j] = a[i] == b[j] ? lengths[i + 1, j + 1] + 1 : Math.Max(lengths[i + 1, j], lengths[i, j + 1]);
            }
        }

        var expected = new bool[a.Count];
        var given = new bool[b.Count];
        int x = 0, y = 0;
        while (x < a.Count && y < b.Count)
        {
            if (a[x] == b[y])
            {
                expected[x++] = true;
                given[y++] = true;
            }
            else if (lengths[x + 1, y] >= lengths[x, y + 1])
            {
                x++;
            }
            else
            {
                y++;
            }
        }

        return (expected, given);
    }
}
