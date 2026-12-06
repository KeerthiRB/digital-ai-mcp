using DigitalAi.Agility.Mcp.Core.Configuration;
using Microsoft.Extensions.Options;

namespace DigitalAi.Agility.Mcp.Core.Client;

/// <summary>
/// Default token accessor backed by configured <see cref="AgilityOptions.AccessToken"/>.
/// </summary>
public sealed class DefaultAgilityTokenAccessor : IAgilityTokenAccessor
{
    private readonly IOptionsMonitor<AgilityOptions> _options;

    public DefaultAgilityTokenAccessor(IOptionsMonitor<AgilityOptions> options)
    {
        _options = options;
    }

    public string? GetAccessToken()
    {
        var token = _options.CurrentValue.AccessToken;
        return string.IsNullOrWhiteSpace(token) ? null : token.Trim();
    }
}
