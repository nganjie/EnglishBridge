using System.ComponentModel;
using EnglishBridge.Mcp.Services;
using ModelContextProtocol.Server;

namespace EnglishBridge.Mcp.Tools;

/// <summary>La charte éditoriale, aussi exposée comme ressource MCP pour les clients qui les lisent.</summary>
[McpServerResourceType]
public sealed class GuideResources
{
    [McpServerResource(UriTemplate = EditorialGuide.ResourceUri, Name = "editorial_guide", Title = "Charte éditoriale", MimeType = "text/markdown")]
    [Description("EnglishBridge editorial guide: programme, method, quality checklist and reference examples.")]
    public static string EditorialGuideText() => EditorialGuide.Text;
}
