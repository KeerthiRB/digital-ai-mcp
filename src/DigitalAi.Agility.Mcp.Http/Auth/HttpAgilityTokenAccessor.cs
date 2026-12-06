using DigitalAi.Agility.Mcp.Core.Client;
using DigitalAi.Agility.Mcp.Core.Configuration;
using Microsoft.Extensions.Options;

namespace DigitalAi.Agility.Mcp.Http.Auth;

/// <summary>
/// Resolves the Digital.ai Agility Access Token for HTTP requests.
/// Optionally supports per-request user token passthrough via X-Agility-Access-Token
/// when Agility:AllowHeaderTokenOverride is explicitly enabled.
/// </summary>
public sealed class HttpAgilityTokenAccessor : IAgilityTokenAccessor
{
    public const string TokenHeaderName = "X-Agility-Access-Token";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IOptionsMonitor<AgilityOptions> _optionsMonitor;

    public HttpAgilityTokenAccessor(
        IHttpContextAccessor httpContextAccessor,
        IOptionsMonitor<AgilityOptions> optionsMonitor)
    {
        _httpContextAccessor = httpContextAccessor;
        _optionsMonitor = optionsMonitor;
    }

    public string? GetAccessToken()
    {
        var options = _optionsMonitor.CurrentValue;

        if (options.AllowHeaderTokenOverride &&
            _httpContextAccessor.HttpContext?.Request.Headers.TryGetValue(TokenHeaderName, out var headerValues) == true)
        {
            var overrideToken = headerValues.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(overrideToken))
            {
                return overrideToken;
            }
        }

        return string.IsNullOrWhiteSpace(options.AccessToken) ? null : options.AccessToken.Trim();
    }
}
