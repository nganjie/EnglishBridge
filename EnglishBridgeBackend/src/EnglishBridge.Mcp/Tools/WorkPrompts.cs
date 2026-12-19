using System.ComponentModel;
using ModelContextProtocol.Server;

namespace EnglishBridge.Mcp.Tools;

/// <summary>Scénarios prêts à l'emploi : l'utilisateur choisit l'un d'eux dans son client MCP (spec charte-editoriale).</summary>
[McpServerPromptType]
public sealed class WorkPrompts
{
    [McpServerPrompt(Name = "fill_level", Title = "Remplir un niveau")]
    [Description("Fill the incomplete themes of a CEFR level, one theme after another, following the editorial guide.")]
    public static string FillLevel(
        [Description("CEFR level, for example a1.")] string level,
        [Description("Optional domain name to limit the work to.")] string? domain = null)
        => $"""
            Read the editorial guide with get_editorial_guide, then list_rejections to avoid past mistakes.
            Call get_coverage for level {level}{(domain is null ? "" : $" and keep only the themes of the domain \"{domain}\"")}.
            If a domain or theme of the guide's programme is missing, create it. Then take the incomplete themes one by one:
            read get_theme_content, add the missing items (add_items, batches of 15 to 25), then a lesson (add_lesson),
            then exercises linked to the items (add_exercises), then an immersion resource (add_resource).
            Check every batch against the guide's checklist before sending it. After each theme, call get_coverage again
            and give a short report: theme, what was added, what remains.
            """;

    [McpServerPrompt(Name = "fill_theme", Title = "Remplir un thème")]
    [Description("Complete one theme at one CEFR level: items, lesson, exercises and resource.")]
    public static string FillTheme(
        [Description("Theme name, as in get_catalog.")] string theme,
        [Description("CEFR level, for example a1.")] string level)
        => $"""
            Read the editorial guide with get_editorial_guide and list_rejections. Find the theme "{theme}" with get_catalog,
            read get_theme_content for level {level} and get_coverage for that level. Add what is missing to reach the
            targets, in this order: items, lesson, exercises linked to the items, immersion resource. Follow the guide's
            checklist and reference examples. End with a short report of what was added.
            """;

    [McpServerPrompt(Name = "cover_mistakes", Title = "Couvrir les erreurs fréquentes")]
    [Description("Turn the learners' frequent mistakes into items, lessons and exercises of the traps domain.")]
    public static string CoverMistakes()
        => """
            Read the editorial guide with get_editorial_guide. Call list_frequent_mistakes and group the mistakes by cause
            (false friend, word order, tense, preposition, pronunciation). For each cause not yet covered in the domain
            "Faux amis et pièges" (check with search_items and get_theme_content), add the items, a short lesson and
            exercises at the learner's level. End with a short report.
            """;

    [McpServerPrompt(Name = "add_saved_words", Title = "Ajouter les mots gardés")]
    [Description("Add as items the words learners saved in immersion that the platform does not cover yet.")]
    public static string AddSavedWords()
        => """
            Read the editorial guide with get_editorial_guide. Call list_saved_words, check each word with search_items,
            and add the missing ones as items in the most suitable theme and level, with their phonetics, translation and
            examples (reuse the learner's sentence when it is natural). End with a short report.
            """;
}
