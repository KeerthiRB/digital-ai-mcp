using DigitalAi.Agility.Mcp.Stdio.Runtime;
using MCPServer.Attributes;

namespace DigitalAi.Agility.Mcp.Stdio.Features;

/// <summary>
/// MCP Tool registrations for the STDIO server using Keerukee.MCPServer.Stdio.
/// Delegates all business logic to the shared DigitalAi.Agility.Mcp.Core service.
/// </summary>
public static class AgilityTools
{
    [McpTool(
        "agility_test_connection",
        "Verifies Digital.ai Agility connectivity using a two-step check: unauthenticated meta.v1/Story check and Bearer-authenticated query.v1 check.",
        Title = "Test Agility Connection",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> TestConnectionAsync(CancellationToken ct = default)
        => ServiceLocator.ScrumService.TestConnectionAsync(ct);

    [McpTool(
        "agility_query",
        "Executes a safe, paginated query against Digital.ai Agility POST /query.v1 with explicit field projection.",
        Title = "Run Agility query.v1",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> QueryAsync(
        [McpParameter("Agility asset type to query (e.g., Story, Defect, Epic, Task, Timebox, Scope, PrimaryWorkitem)")] string from,
        [McpParameter("Comma-separated or JSON array of attribute paths to select (e.g., 'Number,Name,Status.Name,Estimate')")] string selectFields,
        [McpParameter("Optional JSON object for exact where conditions (e.g., '{\"Scope\":\"Scope:0\"}')", required: false)] string? whereJson = null,
        [McpParameter("Optional semicolon-separated or JSON array of filter expressions (e.g., \"AssetState!='Dead';Estimate>0\")", required: false)] string? filters = null,
        [McpParameter("Optional comma-separated sort fields, prefix '-' for descending (e.g., '-ChangeDateUTC,Number')", required: false)] string? sortBy = null,
        [McpParameter("Optional full-text search phrase ('find')", required: false)] string? findText = null,
        [McpParameter("Optional comma-separated fields to search when findText is provided (e.g., 'Number,Name,Description')", required: false)] string? findInFields = null,
        [McpParameter("Optional page size (defaults to server DefaultPageSize=25, capped at MaxPageSize=100)", required: false)] int? pageSize = null,
        [McpParameter("Optional 0-based offset for pagination", required: false)] int? pageStart = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.QueryAsync(from, selectFields, whereJson, filters, sortBy, findText, findInFields, pageSize, pageStart, ct);

    [McpTool(
        "agility_get_asset",
        "Retrieves a single Digital.ai Agility asset by OID token (e.g., 'Story:1207') or asset Number (e.g., 'B-01001', 'D-01002', 'E-01003', 'TK-01004').",
        Title = "Get Agility Asset",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> GetAssetAsync(
        [McpParameter("Asset OID (e.g., 'Story:1207') or asset Number (e.g., 'B-01001')")] string assetOidOrNumber,
        [McpParameter("Optional asset type when looking up by Number (auto-inferred from prefix if omitted)", required: false)] string? assetType = null,
        [McpParameter("Optional comma-separated list of fields to select", required: false)] string? selectFields = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.GetAssetAsync(assetOidOrNumber, assetType, selectFields, ct);

    [McpTool(
        "agility_search_stories",
        "Searches Digital.ai Agility Scrum User Stories (Story) with optional filters for project/scope, team, sprint/timebox, status, owner, and text.",
        Title = "Search Stories",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> SearchStoriesAsync(
        [McpParameter("Optional Scope OID (e.g., 'Scope:1001') or Project Name", required: false)] string? scope = null,
        [McpParameter("Optional Team OID (e.g., 'Team:1005') or Team Name", required: false)] string? team = null,
        [McpParameter("Optional Sprint/Timebox OID (e.g., 'Timebox:1042') or Sprint Name", required: false)] string? timebox = null,
        [McpParameter("Optional Status OID or Status Name (e.g., 'In Progress')", required: false)] string? status = null,
        [McpParameter("Optional Member OID or Owner Name", required: false)] string? owner = null,
        [McpParameter("Optional full-text search phrase across Number, Name, and Description", required: false)] string? searchText = null,
        [McpParameter("Include closed stories (default false returns Active only)", required: false)] bool includeClosed = false,
        [McpParameter("Optional page size (default 25, max 100)", required: false)] int? pageSize = null,
        [McpParameter("Optional 0-based page offset", required: false)] int? pageStart = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.SearchStoriesAsync(scope, team, timebox, status, owner, searchText, includeClosed, pageSize, pageStart, ct);

    [McpTool(
        "agility_search_defects",
        "Searches Digital.ai Agility Defects (Defect) by project/scope, team, sprint/timebox, status, priority, owner, or search text.",
        Title = "Search Defects",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> SearchDefectsAsync(
        [McpParameter("Optional Scope OID or Project Name", required: false)] string? scope = null,
        [McpParameter("Optional Team OID or Team Name", required: false)] string? team = null,
        [McpParameter("Optional Sprint/Timebox OID or Sprint Name", required: false)] string? timebox = null,
        [McpParameter("Optional Status OID or Status Name", required: false)] string? status = null,
        [McpParameter("Optional Priority OID or Priority Name (e.g., 'High')", required: false)] string? priority = null,
        [McpParameter("Optional Member OID or Owner Name", required: false)] string? owner = null,
        [McpParameter("Optional full-text search phrase", required: false)] string? searchText = null,
        [McpParameter("Include closed defects (default false)", required: false)] bool includeClosed = false,
        [McpParameter("Optional page size (default 25, max 100)", required: false)] int? pageSize = null,
        [McpParameter("Optional 0-based page offset", required: false)] int? pageStart = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.SearchDefectsAsync(scope, team, timebox, status, priority, owner, searchText, includeClosed, pageSize, pageStart, ct);

    [McpTool(
        "agility_search_epics",
        "Searches Digital.ai Agility Portfolio Items / Epics (Epic).",
        Title = "Search Epics",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> SearchEpicsAsync(
        [McpParameter("Optional Scope OID or Project Name", required: false)] string? scope = null,
        [McpParameter("Optional Status OID or Status Name", required: false)] string? status = null,
        [McpParameter("Optional Member OID or Owner Name", required: false)] string? owner = null,
        [McpParameter("Optional full-text search phrase", required: false)] string? searchText = null,
        [McpParameter("Include closed epics (default false)", required: false)] bool includeClosed = false,
        [McpParameter("Optional page size (default 25, max 100)", required: false)] int? pageSize = null,
        [McpParameter("Optional 0-based page offset", required: false)] int? pageStart = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.SearchEpicsAsync(scope, status, owner, searchText, includeClosed, pageSize, pageStart, ct);

    [McpTool(
        "agility_list_tasks",
        "Lists Digital.ai Agility Tasks (Task) for a parent Story/Defect, sprint/timebox, owner, or status.",
        Title = "List Tasks",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> ListTasksAsync(
        [McpParameter("Optional parent Story/Defect OID (e.g., 'Story:1207') or Number (e.g., 'B-01001')", required: false)] string? parentOidOrNumber = null,
        [McpParameter("Optional Sprint/Timebox OID or Name", required: false)] string? timebox = null,
        [McpParameter("Optional Member OID or Owner Name", required: false)] string? owner = null,
        [McpParameter("Optional Task Status OID or Name", required: false)] string? status = null,
        [McpParameter("Include closed tasks (default false)", required: false)] bool includeClosed = false,
        [McpParameter("Optional page size (default 25, max 100)", required: false)] int? pageSize = null,
        [McpParameter("Optional 0-based page offset", required: false)] int? pageStart = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.ListTasksAsync(parentOidOrNumber, timebox, owner, status, includeClosed, pageSize, pageStart, ct);

    [McpTool(
        "agility_list_sprints",
        "Lists Digital.ai Agility Sprints / Iterations (Timebox) filtered by state and optional schedule or project scope.",
        Title = "List Sprints",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> ListSprintsAsync(
        [McpParameter("Optional Schedule OID ('Schedule:1001'), Scope OID ('Scope:1001'), or Schedule Name", required: false)] string? scheduleOrScope = null,
        [McpParameter("Sprint state filter", required: false, EnumValues = new[] { "Active", "Future", "Closed", "All" })] string? state = "Active",
        [McpParameter("Optional page size (default 25, max 100)", required: false)] int? pageSize = null,
        [McpParameter("Optional 0-based page offset", required: false)] int? pageStart = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.ListSprintsAsync(scheduleOrScope, state, pageSize, pageStart, ct);

    [McpTool(
        "agility_get_sprint_backlog",
        "Retrieves all Stories and Defects (PrimaryWorkitem) in a Sprint along with Estimate/ToDo totals and status breakdowns.",
        Title = "Get Sprint Backlog",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> GetSprintBacklogAsync(
        [McpParameter("Sprint/Timebox OID (e.g., 'Timebox:1042') or Sprint Name")] string timebox,
        [McpParameter("Optional Team OID or Team Name", required: false)] string? team = null,
        [McpParameter("Optional page size (default 25, max 100)", required: false)] int? pageSize = null,
        [McpParameter("Optional 0-based page offset", required: false)] int? pageStart = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.GetSprintBacklogAsync(timebox, team, pageSize, pageStart, ct);

    [McpTool(
        "agility_list_projects",
        "Lists Digital.ai Agility Projects / Planning Levels (Scope).",
        Title = "List Projects (Scopes)",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> ListProjectsAsync(
        [McpParameter("Optional search text for project name/description", required: false)] string? searchText = null,
        [McpParameter("Include closed projects (default false)", required: false)] bool includeClosed = false,
        [McpParameter("Optional page size (default 25, max 100)", required: false)] int? pageSize = null,
        [McpParameter("Optional 0-based page offset", required: false)] int? pageStart = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.ListProjectsAsync(searchText, includeClosed, pageSize, pageStart, ct);

    [McpTool(
        "agility_list_teams",
        "Lists active Digital.ai Agility Scrum Teams (Team).",
        Title = "List Teams",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> ListTeamsAsync(
        [McpParameter("Optional search text for team name/description", required: false)] string? searchText = null,
        [McpParameter("Optional page size (default 25, max 100)", required: false)] int? pageSize = null,
        [McpParameter("Optional 0-based page offset", required: false)] int? pageStart = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.ListTeamsAsync(searchText, pageSize, pageStart, ct);

    [McpTool(
        "agility_list_members",
        "Lists active Digital.ai Agility Members (Member) to resolve Owner OIDs.",
        Title = "List Members",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> ListMembersAsync(
        [McpParameter("Optional search text matching Name, Nickname, Username, or Email", required: false)] string? searchText = null,
        [McpParameter("Optional page size (default 25, max 100)", required: false)] int? pageSize = null,
        [McpParameter("Optional 0-based page offset", required: false)] int? pageStart = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.ListMembersAsync(searchText, pageSize, pageStart, ct);

    [McpTool(
        "agility_get_asset_history",
        "Retrieves the audit trail / historical snapshots for an Agility asset via rest-1.v1/Hist (or rest-1.oauth.v1/Hist).",
        Title = "Get Asset Audit History",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> GetAssetHistoryAsync(
        [McpParameter("Asset OID (e.g., 'Story:1207', 'Defect:1045')")] string assetOid,
        [McpParameter("Optional comma-separated fields to project in history snapshots", required: false)] string? selectFields = null,
        [McpParameter("Optional page size (default 25, max 100)", required: false)] int? pageSize = null,
        [McpParameter("Optional 0-based page offset", required: false)] int? pageStart = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.GetAssetHistoryAsync(assetOid, selectFields, pageSize, pageStart, ct);

    [McpTool(
        "agility_get_asset_metadata",
        "Inspects your Digital.ai Agility instance schema (attributes, custom fields, relations, and operations) via meta.v1.",
        Title = "Get Asset Schema Metadata",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> GetAssetMetadataAsync(
        [McpParameter("Optional AssetType (e.g., 'Story', 'Defect', 'Task', 'Epic'). Omit to list all asset types.", required: false)] string? assetType = null,
        [McpParameter("Optional substring filter on attribute or type names (e.g., 'Custom_')", required: false)] string? attributeFilter = null,
        [McpParameter("Include read-only attributes when inspecting an AssetType (default false)", required: false)] bool includeReadOnly = false,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.GetAssetMetadataAsync(assetType, attributeFilter, includeReadOnly, ct);

    [McpTool(
        "agility_get_new_asset_template",
        "Retrieves a pre-populated creation template via rest-1.v1/New/{AssetType} to inspect default values.",
        Title = "Get New Asset Template",
        ReadOnlyHint = true,
        IdempotentHint = true)]
    public static Task<string> GetNewAssetTemplateAsync(
        [McpParameter("Asset type (e.g., 'Story', 'Defect', 'Task', 'Epic')")] string assetType,
        [McpParameter("Optional context OID (e.g., 'Scope:0' or parent 'Story:1207')", required: false)] string? contextOid = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.GetNewAssetTemplateAsync(assetType, contextOid, ct);

    [McpTool(
        "agility_create_story",
        "Creates a new Scrum User Story (Story) in Digital.ai Agility.",
        Title = "Create Story",
        ReadOnlyHint = false,
        DestructiveHint = false)]
    public static Task<string> CreateStoryAsync(
        [McpParameter("Story title / Name")] string name,
        [McpParameter("Project/Scope OID (e.g., 'Scope:1001')")] string scopeOid,
        [McpParameter("Optional story description (HTML or plain text)", required: false)] string? description = null,
        [McpParameter("Optional Team OID (e.g., 'Team:1005')", required: false)] string? teamOid = null,
        [McpParameter("Optional Sprint/Timebox OID (e.g., 'Timebox:1042')", required: false)] string? timeboxOid = null,
        [McpParameter("Optional parent Epic OID (e.g., 'Epic:2010')", required: false)] string? epicOid = null,
        [McpParameter("Optional StoryStatus OID (e.g., 'StoryStatus:135')", required: false)] string? statusOid = null,
        [McpParameter("Optional WorkitemPriority OID", required: false)] string? priorityOid = null,
        [McpParameter("Optional Story Estimate (story points)", required: false)] double? estimate = null,
        [McpParameter("Optional comma-separated Member OIDs (e.g., 'Member:20,Member:21')", required: false)] string? ownerOids = null,
        [McpParameter("Optional JSON object of additional or custom attributes (e.g., '{\"Custom_Release\":\"2026.1\"}')", required: false)] string? extraAttributesJson = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.CreateStoryAsync(name, scopeOid, description, teamOid, timeboxOid, epicOid, statusOid, priorityOid, estimate, ownerOids, extraAttributesJson, ct);

    [McpTool(
        "agility_create_defect",
        "Creates a new Defect (Defect) in Digital.ai Agility.",
        Title = "Create Defect",
        ReadOnlyHint = false,
        DestructiveHint = false)]
    public static Task<string> CreateDefectAsync(
        [McpParameter("Defect title / Name")] string name,
        [McpParameter("Project/Scope OID (e.g., 'Scope:1001')")] string scopeOid,
        [McpParameter("Optional defect description / repro steps", required: false)] string? description = null,
        [McpParameter("Optional Team OID", required: false)] string? teamOid = null,
        [McpParameter("Optional Sprint/Timebox OID", required: false)] string? timeboxOid = null,
        [McpParameter("Optional Status OID", required: false)] string? statusOid = null,
        [McpParameter("Optional Priority OID", required: false)] string? priorityOid = null,
        [McpParameter("Optional Estimate", required: false)] double? estimate = null,
        [McpParameter("Optional FoundBy string", required: false)] string? foundBy = null,
        [McpParameter("Optional FoundInBuild string", required: false)] string? foundInBuild = null,
        [McpParameter("Optional comma-separated Member OIDs", required: false)] string? ownerOids = null,
        [McpParameter("Optional JSON object of additional or custom attributes", required: false)] string? extraAttributesJson = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.CreateDefectAsync(name, scopeOid, description, teamOid, timeboxOid, statusOid, priorityOid, estimate, foundBy, foundInBuild, ownerOids, extraAttributesJson, ct);

    [McpTool(
        "agility_create_task",
        "Creates a new Task (Task) under a parent Story or Defect in Digital.ai Agility.",
        Title = "Create Task",
        ReadOnlyHint = false,
        DestructiveHint = false)]
    public static Task<string> CreateTaskAsync(
        [McpParameter("Task title / Name")] string name,
        [McpParameter("Parent Story or Defect OID (e.g., 'Story:1207' or 'Defect:1045')")] string parentOid,
        [McpParameter("Optional task description", required: false)] string? description = null,
        [McpParameter("Optional TaskStatus OID", required: false)] string? statusOid = null,
        [McpParameter("Optional DetailEstimate hours", required: false)] double? detailEstimate = null,
        [McpParameter("Optional remaining ToDo hours", required: false)] double? toDo = null,
        [McpParameter("Optional comma-separated Member OIDs", required: false)] string? ownerOids = null,
        [McpParameter("Optional JSON object of additional or custom attributes", required: false)] string? extraAttributesJson = null,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.CreateTaskAsync(name, parentOid, description, statusOid, detailEstimate, toDo, ownerOids, extraAttributesJson, ct);

    [McpTool(
        "agility_update_asset",
        "Updates attributes on any Digital.ai Agility asset (Story, Defect, Task, Epic, etc.) by OID using a JSON attribute map.",
        Title = "Update Asset",
        ReadOnlyHint = false,
        DestructiveHint = false,
        IdempotentHint = true)]
    public static Task<string> UpdateAssetAsync(
        [McpParameter("Target Asset OID (e.g., 'Story:1207', 'Task:3045')")] string assetOid,
        [McpParameter("JSON object of attributes to update (e.g., '{\"Estimate\":8,\"Status\":\"StoryStatus:135\"}')")] string attributesJson,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.UpdateAssetAsync(assetOid, attributesJson, ct);

    [McpTool(
        "agility_execute_operation",
        "Executes a named Digital.ai Agility lifecycle operation (e.g., Inactivate, Activate, QuickClose, Delete) via rest-1.v1/Data/{AssetType}/{id}?op={operation}.",
        Title = "Execute Asset Lifecycle Operation",
        ReadOnlyHint = false,
        DestructiveHint = true)]
    public static Task<string> ExecuteOperationAsync(
        [McpParameter("Target Asset OID (e.g., 'Story:1207')")] string assetOid,
        [McpParameter("Lifecycle operation name (e.g., 'Inactivate', 'Activate', 'QuickClose', 'Delete')")] string operation,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.ExecuteOperationAsync(assetOid, operation, ct);

    [McpTool(
        "agility_bulk_assets",
        "Executes a batch JSON array of mixed commands (queries, creates, updates, lifecycle executions) in one call via POST /api/asset. Set previewOnly=true to validate without committing.",
        Title = "Execute Bulk api/asset Commands",
        ReadOnlyHint = false,
        DestructiveHint = true)]
    public static Task<string> ExecuteBulkAssetsAsync(
        [McpParameter("JSON array ([...]) of api/asset command objects")] string commandsJson,
        [McpParameter("When true, appends ?previewonly=true to validate without modifying Agility data", required: false)] bool previewOnly = false,
        CancellationToken ct = default)
        => ServiceLocator.ScrumService.ExecuteBulkAssetsAsync(commandsJson, previewOnly, ct);
}
