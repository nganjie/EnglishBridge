using System.ComponentModel;
using System.Text.Json;
using EnglishBridge.Mcp.Services.Interfaces;
using EnglishBridge.Models.Content;
using ModelContextProtocol.Server;

namespace EnglishBridge.Mcp.Tools;

/// <summary>Domaines et thèmes : créer, renommer, activer, déplacer, réordonner, supprimer.</summary>
[McpServerToolType]
public sealed class OrganisationTools(IEnglishBridgeApiClient api)
{
    [McpServerTool(Name = "create_domain", Title = "Create domain")]
    [Description("Create a domain (a large group of themes, e.g. \"Daily life\"). It is placed last. Names are unique, case-insensitive.")]
    public Task<JsonElement> CreateDomainAsync(
        [Description("Domain name, in French (the learner is French-speaking), 100 characters max.")] string name,
        CancellationToken cancellationToken)
        => api.PostAsync("ai/domains", new CreateDomainRequest(name), cancellationToken);

    [McpServerTool(Name = "update_domain", Title = "Update domain", Idempotent = true)]
    [Description("Rename a domain or change whether it is active (visible to the learner). Requires the current version from get_catalog.")]
    public Task<JsonElement> UpdateDomainAsync(
        [Description("Domain id.")] Guid domain_id,
        [Description("New (or same) name.")] string name,
        [Description("Whether the domain is visible to the learner.")] bool is_active,
        [Description("Current version of the domain, from get_catalog.")] uint version,
        CancellationToken cancellationToken)
        => api.PutAsync($"ai/domains/{domain_id}", new UpdateDomainRequest(name, is_active, version), cancellationToken);

    [McpServerTool(Name = "delete_domain", Title = "Delete domain", Destructive = true)]
    [Description("Delete an empty domain (move or delete its themes first). The deletion is recorded in the journal.")]
    public async Task<string> DeleteDomainAsync([Description("Domain id.")] Guid domain_id, CancellationToken cancellationToken)
    {
        await api.DeleteAsync($"ai/domains/{domain_id}", cancellationToken);
        return $"Domain {domain_id} deleted.";
    }

    [McpServerTool(Name = "reorder_domains", Title = "Reorder domains", Idempotent = true)]
    [Description("Set the order of all domains. The list must contain exactly the ids of every existing domain.")]
    public async Task<string> ReorderDomainsAsync(
        [Description("All domain ids, in the new order.")] IReadOnlyList<Guid> domain_ids,
        CancellationToken cancellationToken)
    {
        await api.PutAsync("ai/domains/order", new ReorderRequest(domain_ids), cancellationToken);
        return "Domains reordered.";
    }

    [McpServerTool(Name = "create_theme", Title = "Create theme")]
    [Description("""
        Create a theme in a domain (e.g. "Family and relationships"). It is placed last and is active.
        Theme names are unique within a domain.
        """)]
    public Task<JsonElement> CreateThemeAsync(
        [Description("Domain id, from get_catalog.")] Guid domain_id,
        [Description("Theme name, in French, 100 characters max.")] string name,
        [Description("Optional short description, in French.")] string? description = null,
        CancellationToken cancellationToken = default)
        => api.PostAsync("ai/themes", new CreateThemeRequest(domain_id, name, description), cancellationToken);

    [McpServerTool(Name = "update_theme", Title = "Update theme", Idempotent = true)]
    [Description("""
        Rename or describe a theme, activate or deactivate it, or move it to another domain (it is then placed last).
        Requires the current version from get_catalog.
        """)]
    public Task<JsonElement> UpdateThemeAsync(
        [Description("Theme id.")] Guid theme_id,
        [Description("Domain id: the current one, or another one to move the theme.")] Guid domain_id,
        [Description("New (or same) name.")] string name,
        [Description("Description, or null to clear it.")] string? description,
        [Description("Whether the theme is visible to the learner.")] bool is_active,
        [Description("Current version of the theme, from get_catalog.")] uint version,
        CancellationToken cancellationToken)
        => api.PutAsync($"ai/themes/{theme_id}", new UpdateThemeRequest(domain_id, name, description, is_active, version), cancellationToken);

    [McpServerTool(Name = "delete_theme", Title = "Delete theme", Destructive = true)]
    [Description("Delete an empty theme (delete or move its items and lessons first). The deletion is recorded in the journal.")]
    public async Task<string> DeleteThemeAsync([Description("Theme id.")] Guid theme_id, CancellationToken cancellationToken)
    {
        await api.DeleteAsync($"ai/themes/{theme_id}", cancellationToken);
        return $"Theme {theme_id} deleted.";
    }

    [McpServerTool(Name = "reorder_themes", Title = "Reorder themes", Idempotent = true)]
    [Description("Set the order of the themes of a domain (the learning path order). The list must contain exactly the domain's theme ids.")]
    public async Task<string> ReorderThemesAsync(
        [Description("Domain id.")] Guid domain_id,
        [Description("All theme ids of the domain, in the new order.")] IReadOnlyList<Guid> theme_ids,
        CancellationToken cancellationToken)
    {
        await api.PutAsync($"ai/domains/{domain_id}/themes/order", new ReorderRequest(theme_ids), cancellationToken);
        return "Themes reordered.";
    }
}
