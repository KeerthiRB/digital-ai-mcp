using System.Text.Json;
using DigitalAi.Agility.Mcp.Core.Client;
using DigitalAi.Agility.Mcp.Core.Configuration;
using DigitalAi.Agility.Mcp.Core.Models;
using DigitalAi.Agility.Mcp.Core.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace DigitalAi.Agility.Mcp.Tests;

public sealed class AgilityScrumServiceTests
{
    private sealed class StaticOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    internal sealed class FakeAgilityClient : IAgilityClient
    {
        public AgilityQueryRequest? LastQuery { get; private set; }
        public object[]? LastBulkCommands { get; private set; }
        public bool LastBulkPreviewOnly { get; private set; }
        public (string AssetType, string Id, string Op)? LastOperation { get; private set; }

        public Func<AgilityQueryRequest, string>? QueryResponder { get; set; }
        public Func<string?, string>? MetadataResponder { get; set; }

        public Task<JsonDocument> QueryAsync(AgilityQueryRequest request, CancellationToken cancellationToken = default)
        {
            LastQuery = request;
            var json = QueryResponder?.Invoke(request) ?? """[[{"_oid":"Story:1207","Number":"B-01001","Name":"Sample Story","Estimate":5,"ToDo":3,"AssetType":"Story","Status.Name":"In Progress"}]]""";
            return Task.FromResult(JsonDocument.Parse(json));
        }

        public Task<JsonDocument> GetMetadataAsync(string? assetType = null, CancellationToken cancellationToken = default)
        {
            var json = MetadataResponder?.Invoke(assetType) ?? """
                {
                  "name": "Story",
                  "base": "PrimaryWorkitem",
                  "attributes": {
                    "Name": { "name": "Name", "attributetype": "Text", "isreadonly": false, "isrequired": true },
                    "Custom_Tier": { "name": "Custom_Tier", "attributetype": "Text", "isreadonly": false, "iscustom": true },
                    "ChangeDateUTC": { "name": "ChangeDateUTC", "attributetype": "Date", "isreadonly": true }
                  },
                  "operations": [
                    { "name": "Inactivate" },
                    { "name": "QuickClose" }
                  ]
                }
                """;
            return Task.FromResult(JsonDocument.Parse(json));
        }

        public Task<JsonDocument> GetRestAssetAsync(string assetType, string id, IEnumerable<string>? select = null, CancellationToken cancellationToken = default)
            => Task.FromResult(JsonDocument.Parse($$"""{"id":"{{assetType}}:{{id}}"}"""));

        public Task<JsonDocument> GetAssetHistoryAsync(string assetType, string id, IEnumerable<string>? select = null, int? pageSize = null, int? pageStart = null, CancellationToken cancellationToken = default)
            => Task.FromResult(JsonDocument.Parse("""{"Assets":[{"id":"Story:1207:2"}]}"""));

        public Task<JsonDocument> GetNewAssetTemplateAsync(string assetType, string? contextOid = null, CancellationToken cancellationToken = default)
            => Task.FromResult(JsonDocument.Parse($$"""{"AssetType":"{{assetType}}","Context":"{{contextOid}}"}"""));

        public Task<JsonDocument> ExecuteOperationAsync(string assetType, string id, string operation, CancellationToken cancellationToken = default)
        {
            LastOperation = (assetType, id, operation);
            return Task.FromResult(JsonDocument.Parse($$"""{"id":"{{assetType}}:{{id}}","op":"{{operation}}"}"""));
        }

        public Task<JsonDocument> ExecuteBulkAsync(object[] commands, bool previewOnly = false, CancellationToken cancellationToken = default)
        {
            LastBulkCommands = commands;
            LastBulkPreviewOnly = previewOnly;
            return Task.FromResult(JsonDocument.Parse("""{"count":1,"assetsCreated":["Story:2001"]}"""));
        }
    }

    private static (AgilityScrumService Service, FakeAgilityClient Client) CreateService(bool readOnly = false)
    {
        var opts = new AgilityOptions
        {
            BaseUrl = "https://agility.example.com/Instance",
            AccessToken = "1.super-secret-do-not-leak",
            ReadOnlyMode = readOnly
        };
        var monitor = new StaticOptionsMonitor<AgilityOptions>(opts);
        var fake = new FakeAgilityClient();
        var service = new AgilityScrumService(fake, monitor, new DefaultAgilityTokenAccessor(monitor));
        return (service, fake);
    }

    [Fact]
    public async Task GetSprintBacklogAsync_ComputesTotalsAndStatusBreakdowns()
    {
        var (service, _) = CreateService();
        var fakeClient = new FakeAgilityClient
        {
            QueryResponder = _ => """
                [[
                  {"_oid":"Story:1","Number":"B-101","AssetType":"Story","Status.Name":"In Progress","Estimate":5,"ToDo":4},
                  {"_oid":"Story:2","Number":"B-102","AssetType":"Story","Status.Name":"Done","Estimate":3,"ToDo":0},
                  {"_oid":"Defect:3","Number":"D-201","AssetType":"Defect","Status.Name":"In Progress","Estimate":2,"ToDo":1.5}
                ]]
                """
        };
        var monitor = new StaticOptionsMonitor<AgilityOptions>(new AgilityOptions { BaseUrl = "https://x", AccessToken = "1.x" });
        service = new AgilityScrumService(fakeClient, monitor, new DefaultAgilityTokenAccessor(monitor));

        var json = await service.GetSprintBacklogAsync("Sprint 24", team: "Alpha Team");
        using var doc = JsonDocument.Parse(json);
        var summary = doc.RootElement.GetProperty("summary");

        Assert.Equal(3, summary.GetProperty("itemCount").GetInt32());
        Assert.Equal(10, summary.GetProperty("totalEstimate").GetDouble());
        Assert.Equal(5.5, summary.GetProperty("totalToDo").GetDouble());
        Assert.Equal(2, summary.GetProperty("countByStatus").GetProperty("In Progress").GetInt32());
        Assert.Equal(1, summary.GetProperty("countByStatus").GetProperty("Done").GetInt32());
        Assert.Equal(2, summary.GetProperty("countByAssetType").GetProperty("Story").GetInt32());
        Assert.Equal(1, summary.GetProperty("countByAssetType").GetProperty("Defect").GetInt32());
    }

    [Fact]
    public async Task SearchStoriesAsync_EscapesSingleQuotesInFilterLiterals()
    {
        var (service, client) = CreateService();
        await service.SearchStoriesAsync(team: "O'Brien's Team", scope: "Scope:1001");

        Assert.NotNull(client.LastQuery);
        Assert.Contains("Scope='Scope:1001'", client.LastQuery!.Filter!);
        Assert.Contains("Team.Name='O''Brien''s Team'", client.LastQuery.Filter!);
    }

    [Fact]
    public async Task GetAssetMetadataAsync_FiltersReadOnlyAndSupportsSubstringFilter()
    {
        var (service, _) = CreateService();

        var writableOnly = await service.GetAssetMetadataAsync("Story", attributeFilter: "Custom_", includeReadOnly: false);
        using var doc = JsonDocument.Parse(writableOnly);

        Assert.Equal(1, doc.RootElement.GetProperty("attributeCount").GetInt32());
        Assert.Equal("Custom_Tier", doc.RootElement.GetProperty("attributes")[0].GetProperty("name").GetString());
        Assert.Equal(2, doc.RootElement.GetProperty("operations").GetArrayLength());
    }

    [Fact]
    public async Task ReadOnlyMode_BlocksMutations_AllowsBulkPreview()
    {
        var (service, client) = CreateService(readOnly: true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateStoryAsync("Test", "Scope:0"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAssetAsync("Story:1207", """{"Estimate":8}"""));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ExecuteOperationAsync("Story:1207", "Inactivate"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ExecuteBulkAssetsAsync("""[{"AssetType":"Story","Name":"X","Scope":"Scope:0"}]""", previewOnly: false));

        var preview = await service.ExecuteBulkAssetsAsync("""[{"AssetType":"Story","Name":"X","Scope":"Scope:0"}]""", previewOnly: true);
        Assert.True(client.LastBulkPreviewOnly);
        Assert.Contains("\"previewOnly\": true", preview);
    }

    [Fact]
    public void GetConfigStatusJson_NeverExposesAccessToken()
    {
        var (service, _) = CreateService();
        var status = service.GetConfigStatusJson();

        Assert.Contains("\"hasAccessToken\": true", status);
        Assert.DoesNotContain("super-secret-do-not-leak", status);
    }
}
