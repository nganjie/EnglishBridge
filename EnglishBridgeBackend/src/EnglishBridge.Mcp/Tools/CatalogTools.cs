using System.ComponentModel;
using System.Text.Json;
using EnglishBridge.Mcp.Services.Interfaces;
using EnglishBridge.Models.Content;
using ModelContextProtocol.Server;

namespace EnglishBridge.Mcp.Tools;

/// <summary>Lecture du contenu existant, à consulter avant tout ajout.</summary>
[McpServerToolType]
public sealed class CatalogTools(IEnglishBridgeApiClient api)
{
    [McpServerTool(Name = "get_catalog", Title = "Get catalog", ReadOnly = true, Idempotent = true)]
    [Description("""
        List every domain and theme of the EnglishBridge platform (active or not) with their ids, positions and
        versions, and, for each theme, the number of items and lessons per CEFR level and per status
        (validated, pending_review, rejected). Call this first to know where content is missing.
        """)]
    public Task<JsonElement> GetCatalogAsync(CancellationToken cancellationToken)
        => api.GetAsync("ai/catalog", cancellationToken);

    [McpServerTool(Name = "get_theme_content", Title = "Get theme content", ReadOnly = true, Idempotent = true)]
    [Description("""
        Return all items (words, expressions, chunks, grammar rules) and lessons of a theme, whatever their status,
        optionally for one CEFR level. Read it before adding content to avoid duplicates and to keep a consistent
        progression. Rejected content must not be proposed again.
        """)]
    public Task<JsonElement> GetThemeContentAsync(
        [Description("Theme id, from get_catalog.")] Guid theme_id,
        [Description("Optional CEFR level filter.")] CefrLevel? level = null,
        CancellationToken cancellationToken = default)
        => api.GetAsync(level is null ? $"ai/themes/{theme_id}/content" : $"ai/themes/{theme_id}/content?level={LevelText(level.Value)}", cancellationToken);

    [McpServerTool(Name = "search_items", Title = "Search items", ReadOnly = true, Idempotent = true)]
    [Description("""
        Search items by English or French text (case-insensitive, partial match), across all themes or in one theme.
        Returns at most 20 items with their theme id and status. Use it to check whether a word already exists.
        """)]
    public Task<JsonElement> SearchItemsAsync(
        [Description("Text to look for, in English or French.")] string query,
        [Description("Optional theme id to restrict the search.")] Guid? theme_id = null,
        CancellationToken cancellationToken = default)
    {
        var path = $"ai/items/search?q={Uri.EscapeDataString(query)}";
        return api.GetAsync(theme_id is null ? path : $"{path}&theme_id={theme_id}", cancellationToken);
    }

    internal static string LevelText(CefrLevel level) => level.ToString().ToLowerInvariant();
}
