using DigitalAi.Agility.Mcp.Core.Services;
using McpHttpServer.Attributes;
using Microsoft.Extensions.DependencyInjection;

namespace DigitalAi.Agility.Mcp.Http.Handlers;

/// <summary>
/// MCP Resource and Resource Template handlers hosted via McpHttpServer.
/// </summary>
[McpHandler]
public sealed class AgilityResourceHandlers
{
    private readonly IServiceScopeFactory _scopeFactory;

    public AgilityResourceHandlers(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    [McpResource(
        "agility://config/status",
        "Agility Server Configuration Status",
        "Returns non-sensitive Digital.ai Agility MCP server configuration details (base URL status, REST endpoint mode, page limits, read-only mode).",
        "application/json",
        Title = "Agility Configuration Status")]
    public string GetConfigStatus()
    {
        using var scope = _scopeFactory.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IAgilityScrumService>().GetConfigStatusJson();
    }

    [McpResource(
        "agility://meta/types",
        "Agility Common Scrum Asset Types",
        "Quick reference of Digital.ai Agility Scrum asset types, number prefixes, standard fields, and API endpoints.",
        "application/json",
        Title = "Agility Scrum Asset Types")]
    public string GetCommonAssetTypes()
    {
        using var scope = _scopeFactory.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IAgilityScrumService>().GetCommonAssetTypesGuideJson();
    }

    [McpResourceTemplate(
        "agility://meta/{assetType}",
        "Agility Asset Type Schema (meta.v1)",
        "Dynamically retrieves writable attributes, custom fields, relationships, and valid operations for an Agility asset type from meta.v1.",
        "application/json",
        Title = "Agility Asset Metadata")]
    public async Task<string> GetAssetTypeMetadataAsync(
        [McpParameter("Digital.ai Agility AssetType name (e.g., Story, Defect, Task, Epic)")] string assetType,
        CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAgilityScrumService>();
        return await service.GetAssetMetadataAsync(assetType, attributeFilter: null, includeReadOnly: false, ct);
    }

    [McpResourceTemplate(
        "agility://asset/{assetType}/{id}",
        "Agility Asset Record",
        "Dynamically retrieves a specific Digital.ai Agility asset by AssetType and numeric ID (e.g., agility://asset/Story/1207).",
        "application/json",
        Title = "Agility Asset Lookup")]
    public async Task<string> GetAssetByUriAsync(
        [McpParameter("Digital.ai Agility AssetType name (e.g., Story, Defect, Task)")] string assetType,
        [McpParameter("Numeric asset ID (e.g., 1207)")] string id,
        CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAgilityScrumService>();
        return await service.GetAssetAsync($"{assetType}:{id}", assetType: null, selectFields: null, ct);
    }
}
