using DigitalAi.Agility.Mcp.Core.Services;
using McpHttpServer.Attributes;
using Microsoft.Extensions.DependencyInjection;

namespace DigitalAi.Agility.Mcp.Http.Handlers;

/// <summary>
/// Read-only Digital.ai Agility MCP tools hosted via McpHttpServer (Streamable HTTP).
/// </summary>
[McpHandler]
public sealed class AgilityReadHandlers
{
    private readonly IServiceScopeFactory _scopeFactory;

    public AgilityReadHandlers(IServiceScopeFactory scopeFactory)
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
        "agility_test_connection",
        "Verifies Digital.ai Agility connectivity using a two-step check: unauthenticated meta.v1/Story check and Bearer-authenticated query.v1 check.",
        Title = "Test Agility Connection",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> TestConnectionAsync(CancellationToken ct = default)
        => RunAsync(s => s.TestConnectionAsync(ct));

    [McpTool(
        "agility_query",
        "Executes a safe, paginated query against Digital.ai Agility POST /query.v1 with explicit field projection.",
        Title = "Run Agility query.v1",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> QueryAsync(
        [McpParameter("Agility asset type to query (e.g., Story, Defect, Epic, Task, Timebox, Scope, PrimaryWorkitem)")] string from,
        [McpParameter("Comma-separated or JSON array of attribute paths to select (e.g., 'Number,Name,Status.Name,Estimate')")] string selectFields,
        [McpParameter("Optional JSON object for exact where conditions (e.g., '{\"Scope\":\"Scope:0\"}')")] string? whereJson = null,
        [McpParameter("Optional semicolon-separated or JSON array of filter expressions (e.g., \"AssetState!='Dead';Estimate>0\")")] string? filters = null,
        [McpParameter("Optional comma-separated sort fields, prefix '-' for descending (e.g., '-ChangeDateUTC,Number')")] string? sortBy = null,
        [McpParameter("Optional full-text search phrase ('find')")] string? findText = null,
        [McpParameter("Optional comma-separated fields to search when findText is provided (e.g., 'Number,Name,Description')")] string? findInFields = null,
        [McpParameter("Optional page size (defaults to server DefaultPageSize=25, capped at MaxPageSize=100)")] int? pageSize = null,
        [McpParameter("Optional 0-based offset for pagination")] int? pageStart = null,
        CancellationToken ct = default)
        => RunAsync(s => s.QueryAsync(from, selectFields, whereJson, filters, sortBy, findText, findInFields, pageSize, pageStart, ct));

    [McpTool(
        "agility_get_asset",
        "Retrieves a single Digital.ai Agility asset by OID token (e.g., 'Story:1207') or asset Number (e.g., 'B-01001', 'D-01002', 'E-01003', 'TK-01004').",
        Title = "Get Agility Asset",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> GetAssetAsync(
        [McpParameter("Asset OID (e.g., 'Story:1207') or asset Number (e.g., 'B-01001')")] string assetOidOrNumber,
        [McpParameter("Optional asset type when looking up by Number (auto-inferred from prefix if omitted)")] string? assetType = null,
        [McpParameter("Optional comma-separated list of fields to select")] string? selectFields = null,
        CancellationToken ct = default)
        => RunAsync(s => s.GetAssetAsync(assetOidOrNumber, assetType, selectFields, ct));

    [McpTool(
        "agility_search_stories",
        "Searches Digital.ai Agility Scrum User Stories (Story) with optional filters for project/scope, team, sprint/timebox, status, owner, and text.",
        Title = "Search Stories",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> SearchStoriesAsync(
        [McpParameter("Optional Scope OID (e.g., 'Scope:1001') or Project Name")] string? scope = null,
        [McpParameter("Optional Team OID (e.g., 'Team:1005') or Team Name")] string? team = null,
        [McpParameter("Optional Sprint/Timebox OID (e.g., 'Timebox:1042') or Sprint Name")] string? timebox = null,
        [McpParameter("Optional Status OID or Status Name (e.g., 'In Progress')")] string? status = null,
        [McpParameter("Optional Member OID or Owner Name")] string? owner = null,
        [McpParameter("Optional full-text search phrase across Number, Name, and Description")] string? searchText = null,
        [McpParameter("Include closed stories (default false returns Active only)")] bool includeClosed = false,
        [McpParameter("Optional page size (default 25, max 100)")] int? pageSize = null,
        [McpParameter("Optional 0-based page offset")] int? pageStart = null,
        CancellationToken ct = default)
        => RunAsync(s => s.SearchStoriesAsync(scope, team, timebox, status, owner, searchText, includeClosed, pageSize, pageStart, ct));

    [McpTool(
        "agility_search_defects",
        "Searches Digital.ai Agility Defects (Defect) by project/scope, team, sprint/timebox, status, priority, owner, or search text.",
        Title = "Search Defects",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> SearchDefectsAsync(
        [McpParameter("Optional Scope OID or Project Name")] string? scope = null,
        [McpParameter("Optional Team OID or Team Name")] string? team = null,
        [McpParameter("Optional Sprint/Timebox OID or Sprint Name")] string? timebox = null,
        [McpParameter("Optional Status OID or Status Name")] string? status = null,
        [McpParameter("Optional Priority OID or Priority Name (e.g., 'High')")] string? priority = null,
        [McpParameter("Optional Member OID or Owner Name")] string? owner = null,
        [McpParameter("Optional full-text search phrase")] string? searchText = null,
        [McpParameter("Include closed defects (default false)")] bool includeClosed = false,
        [McpParameter("Optional page size (default 25, max 100)")] int? pageSize = null,
        [McpParameter("Optional 0-based page offset")] int? pageStart = null,
        CancellationToken ct = default)
        => RunAsync(s => s.SearchDefectsAsync(scope, team, timebox, status, priority, owner, searchText, includeClosed, pageSize, pageStart, ct));

    [McpTool(
        "agility_search_epics",
        "Searches Digital.ai Agility Portfolio Items / Epics (Epic).",
        Title = "Search Epics",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> SearchEpicsAsync(
        [McpParameter("Optional Scope OID or Project Name")] string? scope = null,
        [McpParameter("Optional Status OID or Status Name")] string? status = null,
        [McpParameter("Optional Member OID or Owner Name")] string? owner = null,
        [McpParameter("Optional full-text search phrase")] string? searchText = null,
        [McpParameter("Include closed epics (default false)")] bool includeClosed = false,
        [McpParameter("Optional page size (default 25, max 100)")] int? pageSize = null,
        [McpParameter("Optional 0-based page offset")] int? pageStart = null,
        CancellationToken ct = default)
        => RunAsync(s => s.SearchEpicsAsync(scope, status, owner, searchText, includeClosed, pageSize, pageStart, ct));

    [McpTool(
        "agility_list_tasks",
        "Lists Digital.ai Agility Tasks (Task) for a parent Story/Defect, sprint/timebox, owner, or status.",
        Title = "List Tasks",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> ListTasksAsync(
        [McpParameter("Optional parent Story/Defect OID (e.g., 'Story:1207') or Number (e.g., 'B-01001')")] string? parentOidOrNumber = null,
        [McpParameter("Optional Sprint/Timebox OID or Name")] string? timebox = null,
        [McpParameter("Optional Member OID or Owner Name")] string? owner = null,
        [McpParameter("Optional Task Status OID or Name")] string? status = null,
        [McpParameter("Include closed tasks (default false)")] bool includeClosed = false,
        [McpParameter("Optional page size (default 25, max 100)")] int? pageSize = null,
        [McpParameter("Optional 0-based page offset")] int? pageStart = null,
        CancellationToken ct = default)
        => RunAsync(s => s.ListTasksAsync(parentOidOrNumber, timebox, owner, status, includeClosed, pageSize, pageStart, ct));

    [McpTool(
        "agility_list_sprints",
        "Lists Digital.ai Agility Sprints / Iterations (Timebox) filtered by state and optional schedule or project scope.",
        Title = "List Sprints",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> ListSprintsAsync(
        [McpParameter("Optional Schedule OID ('Schedule:1001'), Scope OID ('Scope:1001'), or Schedule Name")] string? scheduleOrScope = null,
        [McpParameter("Sprint state filter", EnumValues = new[] { "Active", "Future", "Closed", "All" })] string? state = "Active",
        [McpParameter("Optional page size (default 25, max 100)")] int? pageSize = null,
        [McpParameter("Optional 0-based page offset")] int? pageStart = null,
        CancellationToken ct = default)
        => RunAsync(s => s.ListSprintsAsync(scheduleOrScope, state, pageSize, pageStart, ct));

    [McpTool(
        "agility_get_sprint_backlog",
        "Retrieves all Stories and Defects (PrimaryWorkitem) in a Sprint along with Estimate/ToDo totals and status breakdowns.",
        Title = "Get Sprint Backlog",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> GetSprintBacklogAsync(
        [McpParameter("Sprint/Timebox OID (e.g., 'Timebox:1042') or Sprint Name")] string timebox,
        [McpParameter("Optional Team OID or Team Name")] string? team = null,
        [McpParameter("Optional page size (default 25, max 100)")] int? pageSize = null,
        [McpParameter("Optional 0-based page offset")] int? pageStart = null,
        CancellationToken ct = default)
        => RunAsync(s => s.GetSprintBacklogAsync(timebox, team, pageSize, pageStart, ct));

    [McpTool(
        "agility_list_projects",
        "Lists Digital.ai Agility Projects / Planning Levels (Scope).",
        Title = "List Projects (Scopes)",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> ListProjectsAsync(
        [McpParameter("Optional search text for project name/description")] string? searchText = null,
        [McpParameter("Include closed projects (default false)")] bool includeClosed = false,
        [McpParameter("Optional page size (default 25, max 100)")] int? pageSize = null,
        [McpParameter("Optional 0-based page offset")] int? pageStart = null,
        CancellationToken ct = default)
        => RunAsync(s => s.ListProjectsAsync(searchText, includeClosed, pageSize, pageStart, ct));

    [McpTool(
        "agility_list_teams",
        "Lists active Digital.ai Agility Scrum Teams (Team).",
        Title = "List Teams",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> ListTeamsAsync(
        [McpParameter("Optional search text for team name/description")] string? searchText = null,
        [McpParameter("Optional page size (default 25, max 100)")] int? pageSize = null,
        [McpParameter("Optional 0-based page offset")] int? pageStart = null,
        CancellationToken ct = default)
        => RunAsync(s => s.ListTeamsAsync(searchText, pageSize, pageStart, ct));

    [McpTool(
        "agility_list_members",
        "Lists active Digital.ai Agility Members (Member) to resolve Owner OIDs.",
        Title = "List Members",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> ListMembersAsync(
        [McpParameter("Optional search text matching Name, Nickname, Username, or Email")] string? searchText = null,
        [McpParameter("Optional page size (default 25, max 100)")] int? pageSize = null,
        [McpParameter("Optional 0-based page offset")] int? pageStart = null,
        CancellationToken ct = default)
        => RunAsync(s => s.ListMembersAsync(searchText, pageSize, pageStart, ct));

    [McpTool(
        "agility_get_asset_history",
        "Retrieves the audit trail / historical snapshots for an Agility asset via rest-1.v1/Hist (or rest-1.oauth.v1/Hist).",
        Title = "Get Asset Audit History",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> GetAssetHistoryAsync(
        [McpParameter("Asset OID (e.g., 'Story:1207', 'Defect:1045')")] string assetOid,
        [McpParameter("Optional comma-separated fields to project in history snapshots")] string? selectFields = null,
        [McpParameter("Optional page size (default 25, max 100)")] int? pageSize = null,
        [McpParameter("Optional 0-based page offset")] int? pageStart = null,
        CancellationToken ct = default)
        => RunAsync(s => s.GetAssetHistoryAsync(assetOid, selectFields, pageSize, pageStart, ct));

    [McpTool(
        "agility_get_asset_metadata",
        "Inspects your Digital.ai Agility instance schema (attributes, custom fields, relations, and operations) via meta.v1.",
        Title = "Get Asset Schema Metadata",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> GetAssetMetadataAsync(
        [McpParameter("Optional AssetType (e.g., 'Story', 'Defect', 'Task', 'Epic'). Omit to list all asset types.")] string? assetType = null,
        [McpParameter("Optional substring filter on attribute or type names (e.g., 'Custom_')")] string? attributeFilter = null,
        [McpParameter("Include read-only attributes when inspecting an AssetType (default false)")] bool includeReadOnly = false,
        CancellationToken ct = default)
        => RunAsync(s => s.GetAssetMetadataAsync(assetType, attributeFilter, includeReadOnly, ct));

    [McpTool(
        "agility_get_new_asset_template",
        "Retrieves a pre-populated creation template via rest-1.v1/New/{AssetType} to inspect default values.",
        Title = "Get New Asset Template",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public Task<string> GetNewAssetTemplateAsync(
        [McpParameter("Asset type (e.g., 'Story', 'Defect', 'Task', 'Epic')")] string assetType,
        [McpParameter("Optional context OID (e.g., 'Scope:0' or parent 'Story:1207')")] string? contextOid = null,
        CancellationToken ct = default)
        => RunAsync(s => s.GetNewAssetTemplateAsync(assetType, contextOid, ct));
}
