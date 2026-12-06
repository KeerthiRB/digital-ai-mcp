namespace DigitalAi.Agility.Mcp.Core.Services;

/// <summary>
/// High-level Scrum and Digital.ai Agility operations shared identically by both STDIO and HTTP MCP servers.
/// Every method returns a clean, compact JSON string ready for MCP tool or resource responses.
/// </summary>
public interface IAgilityScrumService
{
    Task<string> TestConnectionAsync(CancellationToken cancellationToken = default);

    Task<string> QueryAsync(
        string from,
        string selectFields,
        string? whereJson = null,
        string? filters = null,
        string? sortBy = null,
        string? findText = null,
        string? findInFields = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    Task<string> GetAssetAsync(
        string assetOidOrNumber,
        string? assetType = null,
        string? selectFields = null,
        CancellationToken cancellationToken = default);

    Task<string> SearchStoriesAsync(
        string? scope = null,
        string? team = null,
        string? timebox = null,
        string? status = null,
        string? owner = null,
        string? searchText = null,
        bool includeClosed = false,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    Task<string> SearchDefectsAsync(
        string? scope = null,
        string? team = null,
        string? timebox = null,
        string? status = null,
        string? priority = null,
        string? owner = null,
        string? searchText = null,
        bool includeClosed = false,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    Task<string> SearchEpicsAsync(
        string? scope = null,
        string? status = null,
        string? owner = null,
        string? searchText = null,
        bool includeClosed = false,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    Task<string> ListTasksAsync(
        string? parentOidOrNumber = null,
        string? timebox = null,
        string? owner = null,
        string? status = null,
        bool includeClosed = false,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    Task<string> ListSprintsAsync(
        string? scheduleOrScope = null,
        string? state = "Active",
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    Task<string> GetSprintBacklogAsync(
        string timebox,
        string? team = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    Task<string> ListProjectsAsync(
        string? searchText = null,
        bool includeClosed = false,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    Task<string> ListTeamsAsync(
        string? searchText = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    Task<string> ListMembersAsync(
        string? searchText = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    Task<string> GetAssetHistoryAsync(
        string assetOid,
        string? selectFields = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    Task<string> GetAssetMetadataAsync(
        string? assetType = null,
        string? attributeFilter = null,
        bool includeReadOnly = false,
        CancellationToken cancellationToken = default);

    Task<string> GetNewAssetTemplateAsync(
        string assetType,
        string? contextOid = null,
        CancellationToken cancellationToken = default);

    Task<string> CreateStoryAsync(
        string name,
        string scopeOid,
        string? description = null,
        string? teamOid = null,
        string? timeboxOid = null,
        string? epicOid = null,
        string? statusOid = null,
        string? priorityOid = null,
        double? estimate = null,
        string? ownerOids = null,
        string? extraAttributesJson = null,
        CancellationToken cancellationToken = default);

    Task<string> CreateDefectAsync(
        string name,
        string scopeOid,
        string? description = null,
        string? teamOid = null,
        string? timeboxOid = null,
        string? statusOid = null,
        string? priorityOid = null,
        double? estimate = null,
        string? foundBy = null,
        string? foundInBuild = null,
        string? ownerOids = null,
        string? extraAttributesJson = null,
        CancellationToken cancellationToken = default);

    Task<string> CreateTaskAsync(
        string name,
        string parentOid,
        string? description = null,
        string? statusOid = null,
        double? detailEstimate = null,
        double? toDo = null,
        string? ownerOids = null,
        string? extraAttributesJson = null,
        CancellationToken cancellationToken = default);

    Task<string> UpdateAssetAsync(
        string assetOid,
        string attributesJson,
        CancellationToken cancellationToken = default);

    Task<string> ExecuteOperationAsync(
        string assetOid,
        string operation,
        CancellationToken cancellationToken = default);

    Task<string> ExecuteBulkAssetsAsync(
        string commandsJson,
        bool previewOnly = false,
        CancellationToken cancellationToken = default);

    string GetConfigStatusJson();

    string GetCommonAssetTypesGuideJson();
}
