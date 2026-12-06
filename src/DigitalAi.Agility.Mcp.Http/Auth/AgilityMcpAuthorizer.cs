using DigitalAi.Agility.Mcp.Core.Configuration;
using Microsoft.Extensions.Options;

namespace DigitalAi.Agility.Mcp.Http.Auth;

/// <summary>
/// Callback-driven per-tool authorization for McpHttpServer ([McpAuthorize]).
/// Automatically hides write/destructive tools from tools/list and blocks direct execution
/// whenever AgilityOptions.ReadOnlyMode is true or the caller sends X-Access-Mode: Read.
/// </summary>
public sealed class AgilityMcpAuthorizer
{
    public const string AccessModeHeaderName = "X-Access-Mode";

    private readonly IOptionsMonitor<AgilityOptions> _agilityOptions;

    public AgilityMcpAuthorizer(IOptionsMonitor<AgilityOptions> agilityOptions)
    {
        _agilityOptions = agilityOptions;
    }

    public bool CanWrite(HttpContext? context)
    {
        if (_agilityOptions.CurrentValue.ReadOnlyMode)
        {
            return false;
        }

        if (context?.Request.Headers.TryGetValue(AccessModeHeaderName, out var modeValues) == true)
        {
            var mode = modeValues.ToString().Trim();
            if (mode.Equals("Read", StringComparison.OrdinalIgnoreCase) ||
                mode.Equals("ReadOnly", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }
}
