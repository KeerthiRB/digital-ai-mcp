namespace DigitalAi.Agility.Mcp.Core.Client;

/// <summary>
/// Resolves the Digital.ai Agility Bearer Access Token for the current operation.
/// Allows STDIO to read from static configuration while HTTP can optionally support per-request header passthrough.
/// </summary>
public interface IAgilityTokenAccessor
{
    /// <summary>
    /// Returns the Access Token to use for the current request, or null/empty if not configured.
    /// </summary>
    string? GetAccessToken();
}
