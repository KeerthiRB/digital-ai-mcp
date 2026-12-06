using DigitalAi.Agility.Mcp.Core;
using DigitalAi.Agility.Mcp.Core.Client;
using DigitalAi.Agility.Mcp.Core.Configuration;
using DigitalAi.Agility.Mcp.Http.Auth;
using DigitalAi.Agility.Mcp.Http.Handlers;
using McpHttpServer;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Optimize Kestrel for Streamable HTTP (HTTP/1.1 & HTTP/2)
builder.ConfigureKestrelForMcp();

builder.Services.AddHttpContextAccessor();

// Bind and apply environment overrides for HTTP host options
builder.Services.AddOptions<McpHttpHostOptions>()
    .Bind(builder.Configuration.GetSection(McpHttpHostOptions.SectionName))
    .PostConfigure(opts => opts.ApplyEnvironmentOverrides());

var hostOptions = new McpHttpHostOptions();
builder.Configuration.GetSection(McpHttpHostOptions.SectionName).Bind(hostOptions);
hostOptions.ApplyEnvironmentOverrides();

// Register shared Digital.ai Agility core services with HTTP-aware token accessor
builder.Services.AddSingleton<IAgilityTokenAccessor, HttpAgilityTokenAccessor>();
builder.Services.AddDigitalAiAgilityCore(builder.Configuration);
builder.Services.AddSingleton<AgilityMcpAuthorizer>();

// Register McpHttpServer (Streamable HTTP across MCP 2024-11-05 through 2026-07-28)
builder.Services.AddMcpHttpServer(options =>
{
    options.ServerName = "digitalai-agility-scrum-http";
    options.ServerVersion = "1.0.0";
    options.ServerTitle = "Digital.ai Agility Scrum MCP Server";
    options.Endpoint = string.IsNullOrWhiteSpace(hostOptions.Endpoint) ? "/mcp" : hostOptions.Endpoint;
    options.StatelessMode = hostOptions.StatelessMode;
    options.UseDefaultCors = hostOptions.UseDefaultCors;
    options.ListCacheTtlMs = hostOptions.ListCacheTtlMs;
    options.EnableTasksExtension = hostOptions.EnableTasksExtension;
    options.Instructions =
        "Use these tools to query and manage Digital.ai Agility (VersionOne) Scrum stories, defects, epics, tasks, sprints, projects, teams, and schema metadata. " +
        "Inspect agility://meta/{assetType} or call agility_get_asset_metadata before referencing custom fields.";

    foreach (var origin in hostOptions.AllowedOrigins)
    {
        if (!string.IsNullOrWhiteSpace(origin))
        {
            options.AllowedOrigins.Add(origin.Trim());
        }
    }

    if (hostOptions.OAuthProtectedResource.Enabled &&
        hostOptions.OAuthProtectedResource.AuthorizationServers.Count > 0)
    {
        options.OAuthProtectedResource = new McpOAuthProtectedResourceOptions
        {
            Resource = hostOptions.OAuthProtectedResource.Resource,
            AuthorizationServers = [.. hostOptions.OAuthProtectedResource.AuthorizationServers],
            ScopesSupported = [.. hostOptions.OAuthProtectedResource.ScopesSupported]
        };
    }
});

var app = builder.Build();

// Optional API key middleware (active only when McpHttp:ApiKey or MCP_API_KEY is configured)
app.UseMiddleware<ApiKeyAuthMiddleware>();

// Health check endpoint for Azure App Service, Entra App Proxy, Dev Tunnels, and monitoring
app.MapGet("/health", (IOptionsMonitor<AgilityOptions> agilityOpts, IOptionsMonitor<McpHttpHostOptions> mcpOpts) =>
{
    var a = agilityOpts.CurrentValue;
    var m = mcpOpts.CurrentValue;
    return Results.Ok(new
    {
        status = "healthy",
        service = "digitalai-agility-scrum-http",
        endpoint = m.Endpoint,
        statelessMode = m.StatelessMode,
        apiKeyProtected = !string.IsNullOrWhiteSpace(m.ApiKey),
        agilityBaseUrlConfigured = !string.IsNullOrWhiteSpace(a.NormalizedBaseUrl),
        agilityReadOnlyMode = a.ReadOnlyMode
    });
});

// Explicitly register all [McpHandler] types for reliable discovery across hosts and test servers
app.MapMcpHttpServer(
    typeof(AgilityReadHandlers),
    typeof(AgilityWriteHandlers),
    typeof(AgilityResourceHandlers),
    typeof(AgilityPromptHandlers));

app.Run();

public partial class Program;
