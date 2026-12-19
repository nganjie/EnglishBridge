using System.ComponentModel;
using System.Text.Json;
using EnglishBridge.Mcp.Services.Interfaces;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Immersion;
using ModelContextProtocol.Server;

namespace EnglishBridge.Mcp.Tools;

/// <summary>Ressources d'immersion et mots gardés par les apprenants (spec immersion).</summary>
[McpServerToolType]
public sealed class ImmersionTools(IEnglishBridgeApiClient api)
{
    private const string ResourceShape = """
        An immersion resource is real English to watch, listen to or read at one CEFR level, attached to a theme:
        a video, a podcast episode, an article (each with its https link, e.g. BBC Learning English, British Council,
        VOA Learning English, TED) or a short original text read in the app ("reading", text required, no link
        needed). Give a short summary in French that says what the learner will find. Prefer free, stable sources
        without a paywall. A transcript or text (6000 characters at most) lets learners click unknown words.
        """;

    [McpServerTool(Name = "list_resources", Title = "List immersion resources", ReadOnly = true, Idempotent = true)]
    [Description("List immersion resources (all statuses unless one is given), optionally for one theme or level.")]
    public Task<JsonElement> ListResourcesAsync(
        [Description("Only this theme.")] Guid? theme_id = null,
        [Description("Only this CEFR level.")] CefrLevel? level = null,
        [Description("Only this status: pending_review, validated or rejected.")] ContentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (theme_id is not null)
        {
            query.Add($"theme_id={theme_id}");
        }

        if (level is not null)
        {
            query.Add($"level={JsonNamingPolicy.SnakeCaseLower.ConvertName(level.Value.ToString())}");
        }

        if (status is not null)
        {
            query.Add($"status={JsonNamingPolicy.SnakeCaseLower.ConvertName(status.Value.ToString())}");
        }

        var path = query.Count == 0 ? "ai/immersion/resources" : $"ai/immersion/resources?{string.Join('&', query)}";
        return api.GetAsync(path, cancellationToken);
    }

    [McpServerTool(Name = "add_resource", Title = "Add immersion resource")]
    [Description($"Add an immersion resource. {ResourceShape} It waits for the owner's review.")]
    public Task<JsonElement> AddResourceAsync(
        [Description("Theme id, from get_catalog.")] Guid theme_id,
        [Description("CEFR level of the resource.")] CefrLevel level,
        [Description("video, podcast, article or reading.")] ResourceKind kind,
        [Description("Title, as published.")] string title,
        [Description("Short summary in French (500 characters at most).")] string summary,
        [Description("https link; required except for reading.")] string? url = null,
        [Description("Publisher, e.g. \"BBC Learning English\".")] string? source_name = null,
        [Description("Transcript or text; required for reading.")] string? text = null,
        [Description("Duration in minutes, for a video or a podcast.")] int? duration_minutes = null,
        CancellationToken cancellationToken = default)
        => api.PostAsync(
            "ai/immersion/resources",
            new SaveResourceRequest(theme_id, level, kind, title, url, source_name, summary, text, duration_minutes),
            cancellationToken);

    [McpServerTool(Name = "update_resource", Title = "Update immersion resource", Idempotent = true)]
    [Description("Correct an immersion resource. All fields are replaced. Requires the current version. It goes back to the owner's review queue.")]
    public Task<JsonElement> UpdateResourceAsync(
        [Description("Resource id.")] Guid resource_id,
        [Description("Theme id.")] Guid theme_id,
        [Description("CEFR level.")] CefrLevel level,
        [Description("video, podcast, article or reading.")] ResourceKind kind,
        [Description("Title.")] string title,
        [Description("Short summary in French.")] string summary,
        [Description("Current version of the resource.")] uint version,
        [Description("https link; required except for reading.")] string? url = null,
        [Description("Publisher.")] string? source_name = null,
        [Description("Transcript or text; required for reading.")] string? text = null,
        [Description("Duration in minutes.")] int? duration_minutes = null,
        CancellationToken cancellationToken = default)
        => api.PutAsync(
            $"ai/immersion/resources/{resource_id}",
            new SaveResourceRequest(theme_id, level, kind, title, url, source_name, summary, text, duration_minutes, version),
            cancellationToken);

    [McpServerTool(Name = "delete_resource", Title = "Delete immersion resource", Destructive = true)]
    [Description("Delete an immersion resource, for example when its link no longer works.")]
    public async Task<string> DeleteResourceAsync([Description("Resource id.")] Guid resource_id, CancellationToken cancellationToken)
    {
        await api.DeleteAsync($"ai/immersion/resources/{resource_id}", cancellationToken);
        return $"Resource {resource_id} deleted.";
    }

    [McpServerTool(Name = "list_saved_words", Title = "List words saved by learners", ReadOnly = true, Idempotent = true)]
    [Description("""
        Return the words learners click most often in immersion resources, with a sentence where they met them and
        how many learners saved them. Learners are never identified. "covered" is false when no item exists for the
        word or a simple base form of it: add those as items (in the theme that fits, with the sentence as an
        example) so they reach the learners' reviews automatically.
        """)]
    public Task<JsonElement> ListSavedWordsAsync(
        [Description("Maximum number of words, 1 to 100 (default 50).")] int? limit = null,
        CancellationToken cancellationToken = default)
        => api.GetAsync(limit is null ? "ai/immersion/saved-words" : $"ai/immersion/saved-words?limit={limit}", cancellationToken);
}
