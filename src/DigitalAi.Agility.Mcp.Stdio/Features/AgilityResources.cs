using DigitalAi.Agility.Mcp.Stdio.Runtime;
using MCPServer.Attributes;

namespace DigitalAi.Agility.Mcp.Stdio.Features;

/// <summary>
/// MCP Resource and Resource Template registrations for the STDIO server.
/// Exposes Agility schema metadata (meta.v1), configuration status, and direct asset lookups.
/// </summary>
public static class AgilityResources
{
    [McpResource(
        "agility://config/status",
        "Agility Server Configuration Status",
        "Returns non-sensitive Digital.ai Agility MCP server configuration details (base URL status, REST endpoint mode, page limits, read-only mode).",
        "application/json")]
    public static string GetConfigStatus()
        => ServiceLocator.ScrumService.GetConfigStatusJson();

    [McpResource(
        "agility://meta/types",
        "Agility Common Scrum Asset Types",
        "Quick reference of Digital.ai Agility Scrum asset types, number prefixes, standard fields, and API endpoints.",
        "application/json")]
    public static string GetCommonAssetTypes()
        => ServiceLocator.ScrumService.GetCommonAssetTypesGuideJson();

    [McpResourceTemplate(
        "agility://meta/{assetType}",
        "Agility Asset Type Schema (meta.v1)",
        "Dynamically retrieves writable attributes, custom fields, relationships, and valid operations for an Agility asset type from meta.v1.",
        "application/json")]
    public static Task<string> GetAssetTypeMetadataAsync(string assetType, CancellationToken ct = default)
        => ServiceLocator.ScrumService.GetAssetMetadataAsync(assetType, attributeFilter: null, includeReadOnly: false, ct);

    [McpResourceTemplate(
        "agility://asset/{assetType}/{id}",
        "Agility Asset Record",
        "Dynamically retrieves a specific Digital.ai Agility asset by AssetType and numeric ID (e.g., agility://asset/Story/1207).",
        "application/json")]
    public static Task<string> GetAssetByUriAsync(string assetType, string id, CancellationToken ct = default)
        => ServiceLocator.ScrumService.GetAssetAsync($"{assetType}:{id}", assetType: null, selectFields: null, ct);
}
