using System.Text.Json;
using DigitalAi.Agility.Mcp.Core.Client;
using DigitalAi.Agility.Mcp.Core.Configuration;
using DigitalAi.Agility.Mcp.Core.Services;
using DigitalAi.Agility.Mcp.Stdio.Runtime;
using MCPServer.Handlers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DigitalAi.Agility.Mcp.Tests;

public sealed class StdioServerTests
{
    private static ServiceProvider InitializeStdioServices()
    {
        var services = new ServiceCollection();
        services.Configure<AgilityOptions>(o =>
        {
            o.BaseUrl = "https://agility.example.com/Instance";
            o.AccessToken = "1.stdio-test-token";
        });
        services.AddSingleton<IAgilityTokenAccessor, DefaultAgilityTokenAccessor>();
        services.AddSingleton<IAgilityClient, AgilityScrumServiceTests.FakeAgilityClient>();
        services.AddTransient<IAgilityScrumService, AgilityScrumService>();

        var sp = services.BuildServiceProvider();
        ServiceLocator.Initialize(sp);
        return sp;
    }

    [Fact]
    public async Task StdioHost_DiscoversAllToolsResourcesTemplatesAndPrompts_AndExecutesCleanly()
    {
        await using var sp = InitializeStdioServices();
        var stdioAssembly = typeof(ServiceLocator).Assembly;

        var toolHandler = new McpToolHandler(stdioAssembly);
        var templateHandler = new McpResourceTemplateHandler(stdioAssembly);
        var resourceHandler = new McpResourceHandler(stdioAssembly, templateHandler);
        var promptHandler = new McpPromptHandler(stdioAssembly);

        Assert.Equal(21, toolHandler.Count);
        Assert.Equal(2, resourceHandler.Count);
        Assert.Equal(2, templateHandler.Count);
        Assert.Equal(4, promptHandler.Count);

        // Execute tool call via Keerukee.MCPServer.Stdio
        var toolParams = JsonDocument.Parse("""
            {
              "name": "agility_search_stories",
              "arguments": { "scope": "Scope:1001", "pageSize": 10 }
            }
            """).RootElement;
        var toolResultJson = JsonSerializer.Serialize(await toolHandler.HandleToolCallAsync(toolParams));
        using var toolResult = JsonDocument.Parse(toolResultJson);
        Assert.False(toolResult.RootElement.GetProperty("isError").GetBoolean());
        Assert.Contains("B-01001", toolResult.RootElement.GetProperty("content")[0].GetProperty("text").GetString());

        // Execute static resource read
        var statusParams = JsonDocument.Parse("""{"uri":"agility://config/status"}""").RootElement;
        var statusResultJson = JsonSerializer.Serialize(await resourceHandler.HandleResourceReadAsync(statusParams));
        Assert.Contains("hasAccessToken", statusResultJson);
        Assert.DoesNotContain("stdio-test-token", statusResultJson);

        // Execute dynamic resource template read
        var metaParams = JsonDocument.Parse("""{"uri":"agility://meta/Story"}""").RootElement;
        var metaResultJson = JsonSerializer.Serialize(await resourceHandler.HandleResourceReadAsync(metaParams));
        Assert.Contains("Custom_Tier", metaResultJson);

        // Execute prompt
        var promptParams = JsonDocument.Parse("""
            {
              "name": "sprint_standup_summary",
              "arguments": { "timebox": "Sprint 24", "team": "Alpha" }
            }
            """).RootElement;
        var promptResultJson = JsonSerializer.Serialize(await promptHandler.HandlePromptGetAsync(promptParams));
        Assert.Contains("Sprint 24", promptResultJson);
        Assert.Contains("Alpha", promptResultJson);
    }
}
