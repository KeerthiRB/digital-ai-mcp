namespace DigitalAi.Agility.Mcp.Core.Configuration;

/// <summary>
/// Configuration options for connecting to a Digital.ai Agility (formerly VersionOne) instance.
/// Supports configuration via appsettings.json ("Agility" section) or environment variables
/// (AGILITY_BASE_URL, AGILITY_ACCESS_TOKEN, AGILITY_USE_OAUTH_REST, AGILITY_READ_ONLY, etc.).
/// </summary>
public sealed class AgilityOptions
{
    public const string SectionName = "Agility";

    /// <summary>
    /// Base URL of the Digital.ai Agility instance, e.g. "https://wwwXX.agility.us.digital.ai/YourInstance".
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Digital.ai Agility personal or service-account Access Token (typically starts with "1.").
    /// Sent via Authorization: Bearer &lt;token&gt;.
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// When true, uses "rest-1.oauth.v1" instead of "rest-1.v1" for REST endpoints (Hist, New, Data operations).
    /// Required for on-premises IIS instances using Windows Integrated Authentication so Bearer tokens do not trigger NTLM challenges.
    /// </summary>
    public bool UseOAuthRestEndpoint { get; set; } = false;

    /// <summary>
    /// Default page size enforced on query.v1 requests to protect LLM context windows.
    /// Agility has no default server-side page limit.
    /// </summary>
    public int DefaultPageSize { get; set; } = 25;

    /// <summary>
    /// Maximum allowed page size for any single query.v1 request.
    /// </summary>
    public int MaxPageSize { get; set; } = 100;

    /// <summary>
    /// HTTP request timeout in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Maximum number of retries for transient HTTP errors (429, 502, 503, 504) on idempotent requests.
    /// </summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// When true, blocks all write, create, update, bulk, and lifecycle operations across both STDIO and HTTP hosts.
    /// </summary>
    public bool ReadOnlyMode { get; set; } = false;

    /// <summary>
    /// HTTP host only: when true, permits callers to supply a per-request Digital.ai Agility token via the
    /// X-Agility-Access-Token HTTP header instead of using the server's configured AccessToken.
    /// </summary>
    public bool AllowHeaderTokenOverride { get; set; } = false;

    /// <summary>
    /// Returns the REST API path segment ("rest-1.oauth.v1" or "rest-1.v1").
    /// </summary>
    public string RestEndpointSegment => UseOAuthRestEndpoint ? "rest-1.oauth.v1" : "rest-1.v1";

    /// <summary>
    /// Returns the normalized BaseUrl without a trailing slash.
    /// </summary>
    public string NormalizedBaseUrl => BaseUrl.Trim().TrimEnd('/');

    /// <summary>
    /// Applies standard AGILITY_* environment variable overrides when present.
    /// </summary>
    public void ApplyEnvironmentOverrides()
    {
        ApplyStringEnv("AGILITY_BASE_URL", v => BaseUrl = v);
        ApplyStringEnv("AGILITY_ACCESS_TOKEN", v => AccessToken = v);
        ApplyBoolEnv("AGILITY_USE_OAUTH_REST", v => UseOAuthRestEndpoint = v);
        ApplyBoolEnv("AGILITY_READ_ONLY", v => ReadOnlyMode = v);
        ApplyBoolEnv("AGILITY_ALLOW_HEADER_TOKEN_OVERRIDE", v => AllowHeaderTokenOverride = v);
        ApplyIntEnv("AGILITY_DEFAULT_PAGE_SIZE", v => DefaultPageSize = v);
        ApplyIntEnv("AGILITY_MAX_PAGE_SIZE", v => MaxPageSize = v);
        ApplyIntEnv("AGILITY_TIMEOUT_SECONDS", v => TimeoutSeconds = v);
        ApplyIntEnv("AGILITY_MAX_RETRIES", v => MaxRetries = v);
    }

    public int ClampPageSize(int? requestedSize)
    {
        var max = MaxPageSize > 0 ? MaxPageSize : 100;
        var def = DefaultPageSize > 0 ? Math.Min(DefaultPageSize, max) : Math.Min(25, max);
        if (!requestedSize.HasValue || requestedSize.Value <= 0)
        {
            return def;
        }

        return Math.Clamp(requestedSize.Value, 1, max);
    }

    public int ClampPageStart(int? requestedStart)
        => requestedStart.HasValue && requestedStart.Value > 0 ? requestedStart.Value : 0;

    private static void ApplyStringEnv(string key, Action<string> setter)
    {
        var value = Environment.GetEnvironmentVariable(key);
        if (!string.IsNullOrWhiteSpace(value))
        {
            setter(value.Trim());
        }
    }

    private static void ApplyBoolEnv(string key, Action<bool> setter)
    {
        var value = Environment.GetEnvironmentVariable(key);
        if (!string.IsNullOrWhiteSpace(value) && bool.TryParse(value.Trim(), out var parsed))
        {
            setter(parsed);
        }
    }

    private static void ApplyIntEnv(string key, Action<int> setter)
    {
        var value = Environment.GetEnvironmentVariable(key);
        if (!string.IsNullOrWhiteSpace(value) && int.TryParse(value.Trim(), out var parsed))
        {
            setter(parsed);
        }
    }
}
