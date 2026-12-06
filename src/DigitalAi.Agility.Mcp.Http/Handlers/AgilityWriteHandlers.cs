using DigitalAi.Agility.Mcp.Core.Services;
using DigitalAi.Agility.Mcp.Http.Auth;
using McpHttpServer.Attributes;
using Microsoft.Extensions.DependencyInjection;

namespace DigitalAi.Agility.Mcp.Http.Handlers;

/// <summary>
/// Write and lifecycle Digital.ai Agility MCP tools hosted via McpHttpServer (Streamable HTTP).
/// Protected by [McpAuthorize] so ReadOnlyMode or X-Access-Mode: Read automatically hides these
/// tools from tools/list and blocks direct tools/call invocation.
/// </summary>
[McpHandler]
[McpAuthorize(typeof(AgilityMcpAuthorizer), nameof(AgilityMcpAuthorizer.CanWrite))]
public sealed class AgilityWriteHandlers
{
    private readonly IServiceScopeFactory _scopeFactory;

    public AgilityWriteHandlers(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    private async Task<string> RunAsync(Func<IAgilityScrumService, Task<string>> action)
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAgilityScrumService>();
        return await action(service);
    }

    [McpTool(
        "agility_create_story",
        "Creates a new Scrum User Story (Story) in Digital.ai Agility.",
        Title = "Create Story",
        ReadOnlyHint = false,
        DestructiveHint = false)]
    public Task<string> CreateStoryAsync(
        [McpParameter("Story title / Name")] string name,
        [McpParameter("Project/Scope OID (e.g., 'Scope:1001')")] string scopeOid,
        [McpParameter("Optional story description (HTML or plain text)")] string? description = null,
        [McpParameter("Optional Team OID (e.g., 'Team:1005')")] string? teamOid = null,
        [McpParameter("Optional Sprint/Timebox OID (e.g., 'Timebox:1042')")] string? timeboxOid = null,
        [McpParameter("Optional parent Epic OID (e.g., 'Epic:2010')")] string? epicOid = null,
        [McpParameter("Optional StoryStatus OID (e.g., 'StoryStatus:135')")] string? statusOid = null,
        [McpParameter("Optional WorkitemPriority OID")] string? priorityOid = null,
        [McpParameter("Optional Story Estimate (story points)")] double? estimate = null,
        [McpParameter("Optional comma-separated Member OIDs (e.g., 'Member:20,Member:21')")] string? ownerOids = null,
        [McpParameter("Optional JSON object of additional or custom attributes")] string? extraAttributesJson = null,
        CancellationToken ct = default)
        => RunAsync(s => s.CreateStoryAsync(name, scopeOid, description, teamOid, timeboxOid, epicOid, statusOid, priorityOid, estimate, ownerOids, extraAttributesJson, ct));

    [McpTool(
        "agility_create_defect",
        "Creates a new Defect (Defect) in Digital.ai Agility.",
        Title = "Create Defect",
        ReadOnlyHint = false,
        DestructiveHint = false)]
    public Task<string> CreateDefectAsync(
        [McpParameter("Defect title / Name")] string name,
        [McpParameter("Project/Scope OID (e.g., 'Scope:1001')")] string scopeOid,
        [McpParameter("Optional defect description / repro steps")] string? description = null,
        [McpParameter("Optional Team OID")] string? teamOid = null,
        [McpParameter("Optional Sprint/Timebox OID")] string? timeboxOid = null,
        [McpParameter("Optional Status OID")] string? statusOid = null,
        [McpParameter("Optional Priority OID")] string? priorityOid = null,
        [McpParameter("Optional Estimate")] double? estimate = null,
        [McpParameter("Optional FoundBy string")] string? foundBy = null,
        [McpParameter("Optional FoundInBuild string")] string? foundInBuild = null,
        [McpParameter("Optional comma-separated Member OIDs")] string? ownerOids = null,
        [McpParameter("Optional JSON object of additional or custom attributes")] string? extraAttributesJson = null,
        CancellationToken ct = default)
        => RunAsync(s => s.CreateDefectAsync(name, scopeOid, description, teamOid, timeboxOid, statusOid, priorityOid, estimate, foundBy, foundInBuild, ownerOids, extraAttributesJson, ct));

    [McpTool(
        "agility_create_task",
        "Creates a new Task (Task) under a parent Story or Defect in Digital.ai Agility.",
        Title = "Create Task",
        ReadOnlyHint = false,
        DestructiveHint = false)]
    public Task<string> CreateTaskAsync(
        [McpParameter("Task title / Name")] string name,
        [McpParameter("Parent Story or Defect OID (e.g., 'Story:1207' or 'Defect:1045')")] string parentOid,
        [McpParameter("Optional task description")] string? description = null,
        [McpParameter("Optional TaskStatus OID")] string? statusOid = null,
        [McpParameter("Optional DetailEstimate hours")] double? detailEstimate = null,
        [McpParameter("Optional remaining ToDo hours")] double? toDo = null,
        [McpParameter("Optional comma-separated Member OIDs")] string? ownerOids = null,
        [McpParameter("Optional JSON object of additional or custom attributes")] string? extraAttributesJson = null,
        CancellationToken ct = default)
        => RunAsync(s => s.CreateTaskAsync(name, parentOid, description, statusOid, detailEstimate, toDo, ownerOids, extraAttributesJson, ct));

    [McpTool(
        "agility_update_asset",
        "Updates attributes on any Digital.ai Agility asset (Story, Defect, Task, Epic, etc.) by OID using a JSON attribute map.",
        Title = "Update Asset",
        ReadOnlyHint = false,
        DestructiveHint = false,
        IdempotentHint = true)]
    public Task<string> UpdateAssetAsync(
        [McpParameter("Target Asset OID (e.g., 'Story:1207', 'Task:3045')")] string assetOid,
        [McpParameter("JSON object of attributes to update (e.g., '{\"Estimate\":8,\"Status\":\"StoryStatus:135\"}')")] string attributesJson,
        CancellationToken ct = default)
        => RunAsync(s => s.UpdateAssetAsync(assetOid, attributesJson, ct));

    [McpTool(
        "agility_execute_operation",
        "Executes a named Digital.ai Agility lifecycle operation (e.g., Inactivate, Activate, QuickClose, Delete) via rest-1.v1/Data/{AssetType}/{id}?op={operation}.",
        Title = "Execute Asset Lifecycle Operation",
        ReadOnlyHint = false,
        DestructiveHint = true)]
    public Task<string> ExecuteOperationAsync(
        [McpParameter("Target Asset OID (e.g., 'Story:1207')")] string assetOid,
        [McpParameter("Lifecycle operation name (e.g., 'Inactivate', 'Activate', 'QuickClose', 'Delete')")] string operation,
        CancellationToken ct = default)
        => RunAsync(s => s.ExecuteOperationAsync(assetOid, operation, ct));

    [McpTool(
        "agility_bulk_assets",
        "Executes a batch JSON array of mixed commands (queries, creates, updates, lifecycle executions) in one call via POST /api/asset. Set previewOnly=true to validate without committing.",
        Title = "Execute Bulk api/asset Commands",
        ReadOnlyHint = false,
        DestructiveHint = true)]
    public Task<string> ExecuteBulkAssetsAsync(
        [McpParameter("JSON array ([...]) of api/asset command objects")] string commandsJson,
        [McpParameter("When true, appends ?previewonly=true to validate without modifying Agility data")] bool previewOnly = false,
        CancellationToken ct = default)
        => RunAsync(s => s.ExecuteBulkAssetsAsync(commandsJson, previewOnly, ct));
}
