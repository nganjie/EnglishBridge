namespace EnglishBridge.Api.Services;

/// <summary>
/// Formes de base probables d'un mot anglais déjà normalisé, la forme exacte en premier : pluriel, 3e personne,
/// passé et participe en -ing (spec immersion, IM5). Volontairement simple : sans dictionnaire, une forme
/// irrégulière (« went ») ne se rattache qu'à un élément qui l'a telle quelle.
/// </summary>
public static class WordForms
{
    public static IReadOnlyList<string> Candidates(string word)
    {
        var forms = new List<string>();
        void Add(string form)
        {
            if (form.Length >= 2 && !forms.Contains(form))
            {
                forms.Add(form);
            }
        }

        Add(word);
        var w = word.EndsWith("'s", StringComparison.Ordinal) ? word[..^2] : word;
        Add(w);

        if (w.EndsWith("ies", StringComparison.Ordinal))
        {
            Add(w[..^3] + "y");
        }

        if (w.EndsWith("es", StringComparison.Ordinal))
        {
            Add(w[..^2]);
        }

        if (w.EndsWith('s') && !w.EndsWith("ss", StringComparison.Ordinal))
        {
            Add(w[..^1]);
        }

        if (w.EndsWith("ied", StringComparison.Ordinal))
        {
            Add(w[..^3] + "y");
        }

        if (w.EndsWith("ed", StringComparison.Ordinal))
        {
            Undouble(w[..^2], Add);
            Add(w[..^1]);
        }

        if (w.EndsWith("ing", StringComparison.Ordinal))
        {
            Undouble(w[..^3], Add);
            Add(w[..^3] + "e");
        }

        foreach (var form in forms.ToList())
        {
            Add("to " + form);
        }

        return forms;
    }

    /// <summary>« stopp » → « stopp » puis « stop » (stopped, running).</summary>
    private static void Undouble(string stem, Action<string> add)
    {
        add(stem);
        if (stem.Length >= 3 && stem[^1] == stem[^2] && !"aeiou".Contains(stem[^1]))
        {
            add(stem[..^1]);
        }
    }
}
