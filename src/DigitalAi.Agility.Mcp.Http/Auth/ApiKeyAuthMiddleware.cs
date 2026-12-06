using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace DigitalAi.Agility.Mcp.Http.Auth;

/// <summary>
/// Optional constant-time API key authentication middleware for the Streamable HTTP MCP endpoint.
/// Active only when McpHttp:ApiKey (or MCP_API_KEY) is configured.
/// Accepts either the configured API key header (default X-API-Key) or Authorization: Bearer &lt;key&gt;.
/// </summary>
public sealed class ApiKeyAuthMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IOptionsMonitor<McpHttpHostOptions> _optionsMonitor;

    public ApiKeyAuthMiddleware(RequestDelegate next, IOptionsMonitor<McpHttpHostOptions> optionsMonitor)
    {
        _next = next;
        _optionsMonitor = optionsMonitor;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var options = _optionsMonitor.CurrentValue;
        var expectedKey = options.ApiKey;

        // Disabled when no API key is configured; always allow health & well-known discovery endpoints.
        if (string.IsNullOrWhiteSpace(expectedKey) ||
            HttpMethods.IsOptions(context.Request.Method) ||
            context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.StartsWithSegments("/.well-known", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var headerName = string.IsNullOrWhiteSpace(options.ApiKeyHeaderName) ? "X-API-Key" : options.ApiKeyHeaderName;
        string? providedKey = null;

        if (context.Request.Headers.TryGetValue(headerName, out var customHeader))
        {
            providedKey = customHeader.ToString().Trim();
        }
        else if (context.Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            var rawAuth = authHeader.ToString().Trim();
            if (rawAuth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                providedKey = rawAuth["Bearer ".Length..].Trim();
            }
        }

        if (string.IsNullOrEmpty(providedKey) || !FixedTimeEquals(providedKey, expectedKey.Trim()))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json";
            context.Response.Headers.WWWAuthenticate = $"Bearer realm=\"Digital.ai Agility MCP\", header=\"{headerName}\"";
            var payload = JsonSerializer.Serialize(new
            {
                error = "unauthorized",
                message = $"Missing or invalid API key. Supply '{headerName}' or 'Authorization: Bearer <api-key>'."
            });
            await context.Response.WriteAsync(payload);
            return;
        }

        await _next(context);
    }

    private static bool FixedTimeEquals(string a, string b)
    {
        var bytesA = Encoding.UTF8.GetBytes(a);
        var bytesB = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(bytesA, bytesB);
    }
}
