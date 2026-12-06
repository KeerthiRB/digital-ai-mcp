using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DigitalAi.Agility.Mcp.Core.Configuration;
using DigitalAi.Agility.Mcp.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DigitalAi.Agility.Mcp.Core.Client;

/// <summary>
/// Production HTTP client for Digital.ai Agility (formerly VersionOne).
/// Enforces JSON Accept/Content-Type headers, safe pagination, input validation, Bearer token auth,
/// IIS OAuth REST endpoint support, and bounded retries for transient errors on read operations.
/// </summary>
public sealed partial class AgilityClient : IAgilityClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = null,
        WriteIndented = false
    };

    private readonly HttpClient _httpClient;
    private readonly IOptionsMonitor<AgilityOptions> _optionsMonitor;
    private readonly IAgilityTokenAccessor _tokenAccessor;
    private readonly ILogger<AgilityClient> _logger;

    public AgilityClient(
        HttpClient httpClient,
        IOptionsMonitor<AgilityOptions> optionsMonitor,
        IAgilityTokenAccessor tokenAccessor,
        ILogger<AgilityClient> logger)
    {
        _httpClient = httpClient;
        _optionsMonitor = optionsMonitor;
        _tokenAccessor = tokenAccessor;
        _logger = logger;
    }

    public async Task<JsonDocument> QueryAsync(AgilityQueryRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateIdentifier(request.From, nameof(request.From));

        if (request.Select is null || request.Select.Count == 0)
        {
            throw new ArgumentException("At least one attribute must be specified in 'select' to keep payloads bounded.", nameof(request));
        }

        var options = _optionsMonitor.CurrentValue;
        var safeRequest = new AgilityQueryRequest
        {
            From = request.From.Trim(),
            Select = request.Select,
            Where = request.Where,
            Filter = request.Filter,
            Sort = request.Sort,
            Find = request.Find,
            FindIn = request.FindIn,
            Page = new AgilityQueryPage
            {
                Size = options.ClampPageSize(request.Page?.Size),
                Start = options.ClampPageStart(request.Page?.Start)
            }
        };

        var payload = JsonSerializer.Serialize(safeRequest, SerializerOptions);
        return await SendJsonAsync(
            HttpMethod.Post,
            "query.v1",
            payload,
            requiresAuth: true,
            retryOnTransient: true,
            cancellationToken);
    }

    public async Task<JsonDocument> GetMetadataAsync(string? assetType = null, CancellationToken cancellationToken = default)
    {
        var path = "meta.v1?accept=application/json";
        if (!string.IsNullOrWhiteSpace(assetType))
        {
            var cleaned = assetType.Trim();
            ValidateIdentifier(cleaned, nameof(assetType));
            path = $"meta.v1/{Uri.EscapeDataString(cleaned)}?accept=application/json";
        }

        // meta.v1 does not require authentication per Digital.ai Agility API documentation.
        return await SendJsonAsync(
            HttpMethod.Get,
            path,
            jsonBody: null,
            requiresAuth: false,
            retryOnTransient: true,
            cancellationToken);
    }

    public async Task<JsonDocument> GetRestAssetAsync(
        string assetType,
        string id,
        IEnumerable<string>? select = null,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifier(assetType, nameof(assetType));
        ValidateNumericId(id, nameof(id));

        var options = _optionsMonitor.CurrentValue;
        var queryParams = new List<string> { "accept=application/json" };
        var selectList = select?.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList();
        if (selectList is { Count: > 0 })
        {
            queryParams.Add($"sel={Uri.EscapeDataString(string.Join(",", selectList))}");
        }

        var path = $"{options.RestEndpointSegment}/Data/{Uri.EscapeDataString(assetType.Trim())}/{Uri.EscapeDataString(id.Trim())}?{string.Join("&", queryParams)}";
        return await SendJsonAsync(
            HttpMethod.Get,
            path,
            jsonBody: null,
            requiresAuth: true,
            retryOnTransient: true,
            cancellationToken);
    }

    public async Task<JsonDocument> GetAssetHistoryAsync(
        string assetType,
        string id,
        IEnumerable<string>? select = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifier(assetType, nameof(assetType));
        ValidateNumericId(id, nameof(id));

        var options = _optionsMonitor.CurrentValue;
        var clampedSize = options.ClampPageSize(pageSize);
        var clampedStart = options.ClampPageStart(pageStart);

        var queryParams = new List<string>
        {
            "accept=application/json",
            $"page={clampedSize},{clampedStart}"
        };

        var selectList = select?.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList();
        if (selectList is { Count: > 0 })
        {
            queryParams.Add($"sel={Uri.EscapeDataString(string.Join(",", selectList))}");
        }

        var path = $"{options.RestEndpointSegment}/Hist/{Uri.EscapeDataString(assetType.Trim())}/{Uri.EscapeDataString(id.Trim())}?{string.Join("&", queryParams)}";
        return await SendJsonAsync(
            HttpMethod.Get,
            path,
            jsonBody: null,
            requiresAuth: true,
            retryOnTransient: true,
            cancellationToken);
    }

    public async Task<JsonDocument> GetNewAssetTemplateAsync(
        string assetType,
        string? contextOid = null,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifier(assetType, nameof(assetType));

        var options = _optionsMonitor.CurrentValue;
        var queryParams = new List<string> { "accept=application/json" };
        if (!string.IsNullOrWhiteSpace(contextOid))
        {
            ValidateOid(contextOid.Trim(), nameof(contextOid));
            queryParams.Add($"ctx={Uri.EscapeDataString(contextOid.Trim())}");
        }

        var path = $"{options.RestEndpointSegment}/New/{Uri.EscapeDataString(assetType.Trim())}?{string.Join("&", queryParams)}";
        return await SendJsonAsync(
            HttpMethod.Get,
            path,
            jsonBody: null,
            requiresAuth: true,
            retryOnTransient: true,
            cancellationToken);
    }

    public async Task<JsonDocument> ExecuteOperationAsync(
        string assetType,
        string id,
        string operation,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifier(assetType, nameof(assetType));
        ValidateNumericId(id, nameof(id));
        ValidateIdentifier(operation, nameof(operation));

        var options = _optionsMonitor.CurrentValue;
        var path = $"{options.RestEndpointSegment}/Data/{Uri.EscapeDataString(assetType.Trim())}/{Uri.EscapeDataString(id.Trim())}?op={Uri.EscapeDataString(operation.Trim())}&accept=application/json";

        // Do not auto-retry non-idempotent lifecycle operations.
        return await SendJsonAsync(
            HttpMethod.Post,
            path,
            jsonBody: null,
            requiresAuth: true,
            retryOnTransient: false,
            cancellationToken);
    }

    public async Task<JsonDocument> ExecuteBulkAsync(
        object[] commands,
        bool previewOnly = false,
        CancellationToken cancellationToken = default)
    {
        if (commands is null || commands.Length == 0)
        {
            throw new ArgumentException("At least one command object is required for api/asset.", nameof(commands));
        }

        var path = previewOnly ? "api/asset?previewonly=true" : "api/asset";
        var payload = JsonSerializer.Serialize(commands, SerializerOptions);

        // Only retry if this is a read-only preview request.
        return await SendJsonAsync(
            HttpMethod.Post,
            path,
            payload,
            requiresAuth: true,
            retryOnTransient: previewOnly,
            cancellationToken);
    }

    private async Task<JsonDocument> SendJsonAsync(
        HttpMethod method,
        string relativePath,
        string? jsonBody,
        bool requiresAuth,
        bool retryOnTransient,
        CancellationToken cancellationToken)
    {
        var options = _optionsMonitor.CurrentValue;
        var baseUrl = options.NormalizedBaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new AgilityApiException(
                "Digital.ai Agility BaseUrl is not configured. Set AGILITY_BASE_URL or Agility:BaseUrl in appsettings.json.",
                relativePath);
        }

        string? token = null;
        if (requiresAuth)
        {
            token = _tokenAccessor.GetAccessToken();
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new AgilityApiException(
                    "Digital.ai Agility Access Token is not configured. Set AGILITY_ACCESS_TOKEN or Agility:AccessToken in appsettings.json (or pass X-Agility-Access-Token if header override is enabled).",
                    relativePath);
            }
        }

        var requestUri = $"{baseUrl}/{relativePath.TrimStart('/')}";
        var maxAttempts = retryOnTransient ? Math.Max(1, options.MaxRetries + 1) : 1;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(method, requestUri);
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (requiresAuth && !string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            if (jsonBody is not null)
            {
                request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            }
            else if (method == HttpMethod.Post)
            {
                request.Content = new StringContent(string.Empty, Encoding.UTF8, "application/json");
            }

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            }
            catch (HttpRequestException ex) when (attempt < maxAttempts)
            {
                var delay = ComputeBackoff(attempt, retryAfter: null);
                _logger.LogWarning(ex, "Transient network error calling {Endpoint} (attempt {Attempt}/{Max}). Retrying in {DelayMs}ms.",
                    relativePath, attempt, maxAttempts, delay.TotalMilliseconds);
                await Task.Delay(delay, cancellationToken);
                continue;
            }
            catch (HttpRequestException ex)
            {
                throw new AgilityApiException(
                    $"Network error calling Digital.ai Agility endpoint '{relativePath}': {ex.Message}",
                    relativePath,
                    innerException: ex);
            }

            using (response)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    if (string.IsNullOrWhiteSpace(body))
                    {
                        return JsonDocument.Parse("{}");
                    }

                    try
                    {
                        return JsonDocument.Parse(body);
                    }
                    catch (JsonException)
                    {
                        // Wrap non-JSON responses safely so MCP tools always return valid JSON.
                        var wrapped = JsonSerializer.Serialize(new
                        {
                            statusCode = (int)response.StatusCode,
                            contentType = response.Content.Headers.ContentType?.MediaType,
                            rawBody = Truncate(body, 4000)
                        });
                        return JsonDocument.Parse(wrapped);
                    }
                }

                if (attempt < maxAttempts && IsTransientStatus(response.StatusCode))
                {
                    var delay = ComputeBackoff(attempt, response.Headers.RetryAfter);
                    _logger.LogWarning(
                        "Digital.ai Agility returned {StatusCode} for {Endpoint} (attempt {Attempt}/{Max}). Retrying in {DelayMs}ms.",
                        (int)response.StatusCode, relativePath, attempt, maxAttempts, delay.TotalMilliseconds);
                    await Task.Delay(delay, cancellationToken);
                    continue;
                }

                var hint = response.StatusCode == HttpStatusCode.Unauthorized
                    ? " Verify that your Access Token starts with '1.' and is valid. On IIS with Windows Integrated Authentication, enable AGILITY_USE_OAUTH_REST=true for rest-1 endpoints."
                    : string.Empty;

                throw new AgilityApiException(
                    $"Digital.ai Agility returned HTTP {(int)response.StatusCode} ({response.ReasonPhrase}) for '{relativePath}'.{hint} Body: {Truncate(body, 1000)}",
                    relativePath,
                    response.StatusCode,
                    Truncate(body, 2000));
            }
        }

        throw new AgilityApiException($"Request to '{relativePath}' failed after {maxAttempts} attempts.", relativePath);
    }

    public static void ValidateIdentifier(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value) || !IdentifierRegex().IsMatch(value.Trim()))
        {
            throw new ArgumentException($"Invalid Agility identifier '{value}'. Expected alphanumeric name starting with a letter.", paramName);
        }
    }

    public static void ValidateNumericId(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value) || !NumericIdRegex().IsMatch(value.Trim()))
        {
            throw new ArgumentException($"Invalid numeric Agility asset ID '{value}'. Expected digits only.", paramName);
        }
    }

    public static (string AssetType, string Id) ParseOid(string oid, string paramName = "assetOid")
    {
        if (string.IsNullOrWhiteSpace(oid))
        {
            throw new ArgumentException("Asset OID cannot be empty. Expected format like 'Story:1207'.", paramName);
        }

        var trimmed = oid.Trim();
        ValidateOid(trimmed, paramName);
        var parts = trimmed.Split(':');
        return (parts[0], parts[1]);
    }

    public static void ValidateOid(string oid, string paramName)
    {
        if (string.IsNullOrWhiteSpace(oid) || !OidRegex().IsMatch(oid.Trim()))
        {
            throw new ArgumentException($"Invalid Agility OID '{oid}'. Expected format like 'Story:1207' or 'Scope:0'.", paramName);
        }
    }

    private static bool IsTransientStatus(HttpStatusCode statusCode) => statusCode is
        HttpStatusCode.TooManyRequests or
        HttpStatusCode.BadGateway or
        HttpStatusCode.ServiceUnavailable or
        HttpStatusCode.GatewayTimeout;

    private static TimeSpan ComputeBackoff(int attempt, RetryConditionHeaderValue? retryAfter)
    {
        if (retryAfter?.Delta is TimeSpan delta && delta > TimeSpan.Zero && delta <= TimeSpan.FromSeconds(15))
        {
            return delta;
        }

        var ms = Math.Min(5000, 250 * Math.Pow(2, attempt - 1));
        return TimeSpan.FromMilliseconds(ms);
    }

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
        {
            return value ?? string.Empty;
        }

        return value[..maxLength] + "...(truncated)";
    }

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_]*$")]
    private static partial Regex IdentifierRegex();

    [GeneratedRegex(@"^\d+$")]
    private static partial Regex NumericIdRegex();

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_]*:\d+(:\d+)?$")]
    private static partial Regex OidRegex();
}
