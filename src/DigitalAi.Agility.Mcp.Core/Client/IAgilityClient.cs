using System.Text.Json;
using DigitalAi.Agility.Mcp.Core.Models;

namespace DigitalAi.Agility.Mcp.Core.Client;

/// <summary>
/// Low-level HTTP client contract for Digital.ai Agility APIs:
/// query.v1, rest-1.v1 (or rest-1.oauth.v1), api/asset, and meta.v1.
/// </summary>
public interface IAgilityClient
{
    /// <summary>
    /// Executes a POST /query.v1 query and returns the parsed JSON response.
    /// </summary>
    Task<JsonDocument> QueryAsync(AgilityQueryRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches metadata from GET /meta.v1 or GET /meta.v1/{assetType} (no authentication required).
    /// </summary>
    Task<JsonDocument> GetMetadataAsync(string? assetType = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches a single asset from GET /{rest}/Data/{assetType}/{id}.
    /// </summary>
    Task<JsonDocument> GetRestAssetAsync(string assetType, string id, IEnumerable<string>? select = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches audit history from GET /{rest}/Hist/{assetType}/{id}.
    /// </summary>
    Task<JsonDocument> GetAssetHistoryAsync(
        string assetType,
        string id,
        IEnumerable<string>? select = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches a pre-populated creation template from GET /{rest}/New/{assetType}.
    /// </summary>
    Task<JsonDocument> GetNewAssetTemplateAsync(
        string assetType,
        string? contextOid = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a named lifecycle operation via POST /{rest}/Data/{assetType}/{id}?op={operation}.
    /// </summary>
    Task<JsonDocument> ExecuteOperationAsync(
        string assetType,
        string id,
        string operation,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes one or more commands (create, update, query, execute) via POST /api/asset.
    /// </summary>
    Task<JsonDocument> ExecuteBulkAsync(
        object[] commands,
        bool previewOnly = false,
        CancellationToken cancellationToken = default);
}
