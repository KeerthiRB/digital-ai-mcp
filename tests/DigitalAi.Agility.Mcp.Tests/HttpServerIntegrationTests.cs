using System.Net;
using System.Text;
using System.Text.Json;
using DigitalAi.Agility.Mcp.Core.Client;
using DigitalAi.Agility.Mcp.Core.Configuration;
using DigitalAi.Agility.Mcp.Http.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace DigitalAi.Agility.Mcp.Tests;

public sealed class HttpServerIntegrationTests
{
    private sealed class TestHttpFactory(
        Dictionary<string, string?>? configOverrides = null,
        IAgilityClient? fakeClient = null) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                var baseConfig = new Dictionary<string, string?>
                {
                    ["Agility:BaseUrl"] = "https://agility.example.com/Instance",
                    ["Agility:AccessToken"] = "1.http-test-token",
                    ["Agility:ReadOnlyMode"] = "false",
                    ["McpHttp:StatelessMode"] = "true",
                    ["McpHttp:ApiKey"] = ""
                };

                if (configOverrides is not null)
                {
                    foreach (var kvp in configOverrides)
                    {
                        baseConfig[kvp.Key] = kvp.Value;
                    }
                }

                cfg.AddInMemoryCollection(baseConfig);
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IAgilityClient>();
                services.AddSingleton<IAgilityClient>(fakeClient ?? new AgilityScrumServiceTests.FakeAgilityClient());
            });
        }
    }

    private static async Task<JsonDocument> PostMcpAsync(
        HttpClient client,
        object rpcBody,
        Dictionary<string, string>? headers = null)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent(JsonSerializer.Serialize(rpcBody), Encoding.UTF8, "application/json")
        };
        req.Headers.TryAddWithoutValidation("Accept", "application/json, text/event-stream");
        if (headers is not null)
        {
            foreach (var (k, v) in headers)
            {
                req.Headers.TryAddWithoutValidation(k, v);
            }
        }

        using var resp = await client.SendAsync(req);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        return JsonDocument.Parse(body);
    }

    [Fact]
    public async Task HealthAndCoreMcpLifecycle_WorkEndToEnd()
    {
        await using var factory = new TestHttpFactory();
        using var client = factory.CreateClient();

        // 1. Health endpoint
        var healthResp = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);
        var healthJson = await healthResp.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"healthy\"", healthJson);

        // 2. initialize
        using var initDoc = await PostMcpAsync(client, new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "initialize",
            @params = new
            {
                protocolVersion = "2025-11-25",
                capabilities = new { },
                clientInfo = new { name = "xunit", version = "1.0" }
            }
        });
        Assert.Equal("digitalai-agility-scrum-http",
            initDoc.RootElement.GetProperty("result").GetProperty("serverInfo").GetProperty("name").GetString());

        // 3. tools/list -> all 21 tools
        using var toolsDoc = await PostMcpAsync(client, new { jsonrpc = "2.0", id = 2, method = "tools/list", @params = new { } });
        var tools = toolsDoc.RootElement.GetProperty("result").GetProperty("tools");
        Assert.Equal(21, tools.GetArrayLength());

        // 4. tools/call -> agility_search_stories
        using var callDoc = await PostMcpAsync(client, new
        {
            jsonrpc = "2.0",
            id = 3,
            method = "tools/call",
            @params = new
            {
                name = "agility_search_stories",
                arguments = new { scope = "Scope:1001" }
            }
        });
        var callText = callDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString();
        Assert.Contains("B-01001", callText);

        // 5. resources/list & dynamic template read (agility://meta/Story)
        using var resListDoc = await PostMcpAsync(client, new { jsonrpc = "2.0", id = 4, method = "resources/list", @params = new { } });
        Assert.Equal(2, resListDoc.RootElement.GetProperty("result").GetProperty("resources").GetArrayLength());

        using var metaDoc = await PostMcpAsync(client, new
        {
            jsonrpc = "2.0",
            id = 5,
            method = "resources/read",
            @params = new { uri = "agility://meta/Story" }
        });
        var metaText = metaDoc.RootElement.GetProperty("result").GetProperty("contents")[0].GetProperty("text").GetString();
        Assert.Contains("Custom_Tier", metaText);

        // 6. prompts/list & prompts/get
        using var promptsDoc = await PostMcpAsync(client, new { jsonrpc = "2.0", id = 6, method = "prompts/list", @params = new { } });
        Assert.Equal(4, promptsDoc.RootElement.GetProperty("result").GetProperty("prompts").GetArrayLength());

        using var promptGetDoc = await PostMcpAsync(client, new
        {
            jsonrpc = "2.0",
            id = 7,
            method = "prompts/get",
            @params = new
            {
                name = "sprint_standup_summary",
                arguments = new { timebox = "Sprint 24" }
            }
        });
        Assert.Contains("Sprint 24", promptGetDoc.RootElement.GetRawText());
    }

    [Fact]
    public async Task AccessModeReadHeader_HidesWriteToolsAndBlocksWriteCalls()
    {
        await using var factory = new TestHttpFactory();
        using var client = factory.CreateClient();

        var readHeaders = new Dictionary<string, string> { [AgilityMcpAuthorizer.AccessModeHeaderName] = "Read" };

        using var toolsDoc = await PostMcpAsync(client, new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { } }, readHeaders);
        var tools = toolsDoc.RootElement.GetProperty("result").GetProperty("tools");
        Assert.Equal(15, tools.GetArrayLength());
        Assert.DoesNotContain("agility_create_story", tools.GetRawText());

        using var blockedDoc = await PostMcpAsync(client, new
        {
            jsonrpc = "2.0",
            id = 2,
            method = "tools/call",
            @params = new
            {
                name = "agility_create_story",
                arguments = new { name = "Blocked", scopeOid = "Scope:0" }
            }
        }, readHeaders);

        Assert.True(blockedDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean());
    }

    [Fact]
    public async Task ApiKeyMiddleware_ProtectsMcpEndpoint_WhileKeepingHealthOpen()
    {
        await using var factory = new TestHttpFactory(new Dictionary<string, string?>
        {
            ["McpHttp:ApiKey"] = "top-secret-gateway-key"
        });
        using var client = factory.CreateClient();

        // /health stays accessible for probes
        var healthResp = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);

        // /mcp without key -> 401
        using var unauthReq = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent("""{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}""", Encoding.UTF8, "application/json")
        };
        var unauthResp = await client.SendAsync(unauthReq);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthResp.StatusCode);

        // /mcp with X-API-Key -> 200
        using var okDoc = await PostMcpAsync(
            client,
            new { jsonrpc = "2.0", id = 2, method = "tools/list", @params = new { } },
            new Dictionary<string, string> { ["X-API-Key"] = "top-secret-gateway-key" });
        Assert.Equal(21, okDoc.RootElement.GetProperty("result").GetProperty("tools").GetArrayLength());
    }
}
