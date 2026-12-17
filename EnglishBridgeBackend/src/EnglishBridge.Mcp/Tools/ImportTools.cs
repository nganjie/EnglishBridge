using System.ComponentModel;
using System.Text.Json;
using EnglishBridge.Mcp.Services.Interfaces;
using EnglishBridge.Models.Content;
using ModelContextProtocol.Server;

namespace EnglishBridge.Mcp.Tools;

/// <summary>Import JSON en masse (même format que l'écran d'import de l'administration).</summary>
[McpServerToolType]
public sealed class ImportTools(IEnglishBridgeApiClient api)
{
    [McpServerTool(Name = "import_content", Title = "Import content")]
    [Description("""
        Bulk-load domains, themes, items and lessons in one document. Domains and themes are matched by name and
        created when missing; existing items are skipped as duplicates. Run it with dry_run = true first: nothing is
        written and the report lists what would be created, skipped or refused. Imported content waits for review.
        """)]
    public Task<JsonElement> ImportContentAsync(
        [Description("Document: domains → themes → items and lessons.")] ImportDocument document,
        [Description("True to only check the document and get the report.")] bool dry_run,
        CancellationToken cancellationToken)
        => api.PostAsync(dry_run ? "ai/import?dry_run=true" : "ai/import", document, cancellationToken);
}
