namespace DigitalAi.Agility.Mcp.Http.Auth;

/// <summary>
/// Configuration options for hosting the Digital.ai Agility Streamable HTTP MCP server.
/// </summary>
public sealed class McpHttpHostOptions
{
    public const string SectionName = "McpHttp";

    public string Endpoint { get; set; } = "/mcp";

    /// <summary>
    /// Stateless Streamable HTTP mode is enabled by default for maximum compatibility with
    /// Microsoft Copilot Studio, Power Platform On-Premises Data Gateway, and load-balanced hosts.
    /// </summary>
    public bool StatelessMode { get; set; } = true;

    public bool UseDefaultCors { get; set; } = true;

    public int? ListCacheTtlMs { get; set; } = 60000;

    public bool EnableTasksExtension { get; set; } = true;

    public List<string> AllowedOrigins { get; set; } = [];

    /// <summary>
    /// Optional shared API key required on /mcp requests (e.g., injected via Power Platform
    /// Custom Connector "Set HTTP header" policy when bridging through On-Premises Data Gateway).
    /// Leave empty for unauthenticated localhost development.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Header name checked for the optional API key (in addition to Authorization: Bearer &lt;ApiKey&gt;).
    /// </summary>
    public string ApiKeyHeaderName { get; set; } = "X-API-Key";

    public OAuthDiscoveryOptions OAuthProtectedResource { get; set; } = new();

    public void ApplyEnvironmentOverrides()
    {
        var endpoint = Environment.GetEnvironmentVariable("MCP_ENDPOINT");
        if (!string.IsNullOrWhiteSpace(endpoint)) Endpoint = endpoint.Trim();

        var stateless = Environment.GetEnvironmentVariable("MCP_STATELESS_MODE");
        if (bool.TryParse(stateless, out var parsedStateless)) StatelessMode = parsedStateless;

        var apiKey = Environment.GetEnvironmentVariable("MCP_API_KEY");
        if (!string.IsNullOrWhiteSpace(apiKey)) ApiKey = apiKey.Trim();

        var apiKeyHeader = Environment.GetEnvironmentVariable("MCP_API_KEY_HEADER");
        if (!string.IsNullOrWhiteSpace(apiKeyHeader)) ApiKeyHeaderName = apiKeyHeader.Trim();

        var allowedOrigins = Environment.GetEnvironmentVariable("MCP_ALLOWED_ORIGINS");
        if (!string.IsNullOrWhiteSpace(allowedOrigins))
        {
            AllowedOrigins = allowedOrigins
                .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
        }
    }
}

public sealed class OAuthDiscoveryOptions
{
    public bool Enabled { get; set; } = false;
    public string Resource { get; set; } = string.Empty;
    public List<string> AuthorizationServers { get; set; } = [];
    public List<string> ScopesSupported { get; set; } = [];
}
