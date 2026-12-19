using System.ComponentModel;
using System.Text.Json;
using EnglishBridge.Mcp.Services;
using EnglishBridge.Mcp.Services.Interfaces;
using EnglishBridge.Models.Content;
using ModelContextProtocol.Server;

namespace EnglishBridge.Mcp.Tools;

/// <summary>Charte éditoriale, état d'avancement et motifs de rejet : le cadre de qualité de l'IA (spec charte-editoriale).</summary>
[McpServerToolType]
public sealed class GuideTools(IEnglishBridgeApiClient api)
{
    [McpServerTool(Name = "get_editorial_guide", Title = "Get editorial guide", ReadOnly = true, Idempotent = true)]
    [Description("""
        Return the EnglishBridge editorial guide (Markdown, in French): references to follow (CEFR, English Vocabulary
        Profile, Oxford 3000...), the programme of domains and themes per level, the work method, the quality checklist
        and reference examples for items, lessons, exercises and resources. Read it before adding any content.
        """)]
    public static string GetEditorialGuide() => EditorialGuide.Text;

    [McpServerTool(Name = "get_coverage", Title = "Get coverage", ReadOnly = true, Idempotent = true)]
    [Description("""
        For one CEFR level, list every theme with its validated or pending content (items, lessons, exercises,
        resources; rejected content does not count), the number of pending items, and what is missing to reach the
        target (15 items, 1 lesson, 8 exercises, 1 resource per theme and level). An empty missing list means the
        theme is complete at that level. Use it to choose where to work next.
        """)]
    public Task<JsonElement> GetCoverageAsync(
        [Description("CEFR level.")] CefrLevel level,
        CancellationToken cancellationToken)
        => api.GetAsync($"ai/coverage?level={CatalogTools.LevelText(level)}", cancellationToken);

    [McpServerTool(Name = "list_rejections", Title = "List rejections", ReadOnly = true, Idempotent = true)]
    [Description("""
        List the content rejected by the owner, most recent first, with the rejection reason when one was given
        (items, lessons, exercises and resources). Read it before each work session and do not repeat these mistakes.
        """)]
    public Task<JsonElement> ListRejectionsAsync(
        [Description("Maximum number of rejections, 1 to 100 (default 50).")] int? limit = null,
        CancellationToken cancellationToken = default)
        => api.GetAsync(limit is null ? "ai/rejections" : $"ai/rejections?limit={limit}", cancellationToken);
}
