using System.ComponentModel;
using System.Text.Json;
using EnglishBridge.Mcp.Services.Interfaces;
using EnglishBridge.Models.Content;
using ModelContextProtocol.Server;

namespace EnglishBridge.Mcp.Tools;

/// <summary>Mini-cours bilingues : ajout, correction, suppression.</summary>
[McpServerToolType]
public sealed class LessonTools(IEnglishBridgeApiClient api)
{
    private const string LessonShape = """
        A lesson explains one notion of a theme at one CEFR level, in English and in French: a short summary,
        an explanation, example sentence pairs and common pitfalls for French speakers. Keep it short and precise,
        and base it on recognised references (CEFR descriptors, reputable grammars).
        """;

    [McpServerTool(Name = "add_lesson", Title = "Add lesson")]
    [Description($"Add a bilingual lesson to a theme. {LessonShape} It waits for the owner's review.")]
    public Task<JsonElement> AddLessonAsync(
        [Description("Theme id, from get_catalog.")] Guid theme_id,
        [Description("CEFR level.")] CefrLevel level,
        [Description("Title, in English.")] string title,
        [Description("Summary in English (one or two sentences).")] string summary_en,
        [Description("Summary in French.")] string summary_fr,
        [Description("Explanation in English.")] string explanation_en,
        [Description("Explanation in French.")] string explanation_fr,
        [Description("Example sentence pairs.")] IReadOnlyList<BilingualText> examples,
        [Description("Common pitfalls for French speakers, as sentence pairs (may be empty).")] IReadOnlyList<BilingualText> pitfalls,
        CancellationToken cancellationToken)
        => api.PostAsync(
            "ai/lessons",
            new SaveLessonRequest(theme_id, level, title, summary_en, summary_fr, explanation_en, explanation_fr, examples, pitfalls),
            cancellationToken);

    [McpServerTool(Name = "update_lesson", Title = "Update lesson", Idempotent = true)]
    [Description("Correct a lesson. All fields are replaced. Requires the current version. A corrected lesson goes back to the owner's review queue.")]
    public Task<JsonElement> UpdateLessonAsync(
        [Description("Lesson id.")] Guid lesson_id,
        [Description("Theme id: the current one, or another one to move the lesson.")] Guid theme_id,
        [Description("CEFR level.")] CefrLevel level,
        [Description("Title, in English.")] string title,
        [Description("Summary in English.")] string summary_en,
        [Description("Summary in French.")] string summary_fr,
        [Description("Explanation in English.")] string explanation_en,
        [Description("Explanation in French.")] string explanation_fr,
        [Description("Example sentence pairs.")] IReadOnlyList<BilingualText> examples,
        [Description("Pitfalls, as sentence pairs.")] IReadOnlyList<BilingualText> pitfalls,
        [Description("Current version of the lesson.")] uint version,
        CancellationToken cancellationToken)
        => api.PutAsync(
            $"ai/lessons/{lesson_id}",
            new SaveLessonRequest(theme_id, level, title, summary_en, summary_fr, explanation_en, explanation_fr, examples, pitfalls, version),
            cancellationToken);

    [McpServerTool(Name = "delete_lesson", Title = "Delete lesson", Destructive = true)]
    [Description("Delete a lesson. The deletion is recorded in the journal with the lesson's previous state.")]
    public async Task<string> DeleteLessonAsync([Description("Lesson id.")] Guid lesson_id, CancellationToken cancellationToken)
    {
        await api.DeleteAsync($"ai/lessons/{lesson_id}", cancellationToken);
        return $"Lesson {lesson_id} deleted.";
    }
}
