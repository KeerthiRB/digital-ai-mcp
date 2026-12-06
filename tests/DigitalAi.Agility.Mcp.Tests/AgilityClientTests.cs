using System.Net;
using System.Text;
using System.Text.Json;
using DigitalAi.Agility.Mcp.Core.Client;
using DigitalAi.Agility.Mcp.Core.Configuration;
using DigitalAi.Agility.Mcp.Core.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DigitalAi.Agility.Mcp.Tests;

public sealed class AgilityClientTests
{
    private sealed class StaticOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, int, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        private int _calls;
        public int CallCount => _calls;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var attempt = Interlocked.Increment(ref _calls);
            return handler(request, attempt);
        }
    }

    [Fact]
    public async Task QueryAsync_EnforcesJsonHeadersBearerAuthAndClampedPagination()
    {
        string? capturedAuth = null;
        string? capturedAccept = null;
        string? capturedContentType = null;
        string? capturedBody = null;
        Uri? capturedUri = null;

        var handler = new StubHttpMessageHandler(async (req, _) =>
        {
            capturedUri = req.RequestUri;
            capturedAuth = req.Headers.Authorization?.ToString();
            capturedAccept = req.Headers.Accept.ToString();
            capturedContentType = req.Content?.Headers.ContentType?.MediaType;
            capturedBody = req.Content is not null ? await req.Content.ReadAsStringAsync() : null;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""[[{"_oid":"Story:100","Number":"B-01001","Name":"Login"}]]""", Encoding.UTF8, "application/json")
            };
        });

        var options = new AgilityOptions
        {
            BaseUrl = "https://agility.example.com/Instance/",
            AccessToken = "1.test-secret-token",
            DefaultPageSize = 25,
            MaxPageSize = 50
        };

        var monitor = new StaticOptionsMonitor<AgilityOptions>(options);
        var client = new AgilityClient(
            new HttpClient(handler),
            monitor,
            new DefaultAgilityTokenAccessor(monitor),
            NullLogger<AgilityClient>.Instance);

        using var doc = await client.QueryAsync(new AgilityQueryRequest
        {
            From = "Story",
            Select = ["Number", "Name"],
            Page = new AgilityQueryPage { Size = 999, Start = -5 }
        });

        Assert.Equal("https://agility.example.com/Instance/query.v1", capturedUri?.ToString());
        Assert.Equal("Bearer 1.test-secret-token", capturedAuth);
        Assert.Contains("application/json", capturedAccept);
        Assert.Equal("application/json", capturedContentType);
        Assert.NotNull(capturedBody);

        using var sentJson = JsonDocument.Parse(capturedBody!);
        Assert.Equal(50, sentJson.RootElement.GetProperty("page").GetProperty("size").GetInt32());
        Assert.Equal(0, sentJson.RootElement.GetProperty("page").GetProperty("start").GetInt32());
        Assert.Equal("B-01001", doc.RootElement[0][0].GetProperty("Number").GetString());
    }

    [Fact]
    public async Task GetMetadataAsync_DoesNotRequireAccessToken()
    {
        string? capturedAuth = "unexpected";
        Uri? capturedUri = null;

        var handler = new StubHttpMessageHandler((req, _) =>
        {
            capturedUri = req.RequestUri;
            capturedAuth = req.Headers.Authorization?.ToString();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"name":"Story","attributes":{}}""", Encoding.UTF8, "application/json")
            });
        });

        var options = new AgilityOptions
        {
            BaseUrl = "https://agility.example.com/Instance",
            AccessToken = "" // intentionally unset
        };
        var monitor = new StaticOptionsMonitor<AgilityOptions>(options);
        var client = new AgilityClient(new HttpClient(handler), monitor, new DefaultAgilityTokenAccessor(monitor), NullLogger<AgilityClient>.Instance);

        using var doc = await client.GetMetadataAsync("Story");
        Assert.Equal("https://agility.example.com/Instance/meta.v1/Story?accept=application/json", capturedUri?.ToString());
        Assert.Null(capturedAuth);
        Assert.Equal("Story", doc.RootElement.GetProperty("name").GetString());
    }

    [Fact]
    public async Task RestEndpoints_UseOAuthRestSegment_WhenEnabledForIis()
    {
        var uris = new List<string>();
        var handler = new StubHttpMessageHandler((req, _) =>
        {
            uris.Add(req.RequestUri!.ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            });
        });

        var options = new AgilityOptions
        {
            BaseUrl = "https://agility.corp.local/V1",
            AccessToken = "1.abc",
            UseOAuthRestEndpoint = true
        };
        var monitor = new StaticOptionsMonitor<AgilityOptions>(options);
        var client = new AgilityClient(new HttpClient(handler), monitor, new DefaultAgilityTokenAccessor(monitor), NullLogger<AgilityClient>.Instance);

        using var _1 = await client.GetAssetHistoryAsync("Story", "1207");
        using var _2 = await client.GetNewAssetTemplateAsync("Story", "Scope:0");
        using var _3 = await client.ExecuteOperationAsync("Story", "1207", "Inactivate");

        Assert.All(uris, u => Assert.Contains("/rest-1.oauth.v1/", u));
        Assert.Contains("op=Inactivate", uris[2]);
    }

    [Fact]
    public async Task QueryAsync_RetriesTransient503_WhileExecuteOperationDoesNotRetry()
    {
        var queryHandler = new StubHttpMessageHandler((_, attempt) =>
        {
            if (attempt == 1)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                {
                    Content = new StringContent("temporarily unavailable")
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("[[]]", Encoding.UTF8, "application/json")
            });
        });

        var opHandler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            {
                Content = new StringContent("busy")
            }));

        var options = new AgilityOptions
        {
            BaseUrl = "https://agility.example.com/Instance",
            AccessToken = "1.abc",
            MaxRetries = 2
        };
        var monitor = new StaticOptionsMonitor<AgilityOptions>(options);

        var queryClient = new AgilityClient(new HttpClient(queryHandler), monitor, new DefaultAgilityTokenAccessor(monitor), NullLogger<AgilityClient>.Instance);
        using var doc = await queryClient.QueryAsync(new AgilityQueryRequest
        {
            From = "Story",
            Select = ["Number"],
            Page = new AgilityQueryPage { Size = 1, Start = 0 }
        });
        Assert.Equal(2, queryHandler.CallCount);

        var opClient = new AgilityClient(new HttpClient(opHandler), monitor, new DefaultAgilityTokenAccessor(monitor), NullLogger<AgilityClient>.Instance);
        await Assert.ThrowsAsync<AgilityApiException>(() => opClient.ExecuteOperationAsync("Story", "1207", "Inactivate"));
        Assert.Equal(1, opHandler.CallCount);
    }

    [Theory]
    [InlineData("../Story")]
    [InlineData("Story/../../etc")]
    [InlineData("Story;Drop")]
    public void ValidateIdentifier_RejectsUnsafeNames(string unsafeName)
    {
        Assert.Throws<ArgumentException>(() => AgilityClient.ValidateIdentifier(unsafeName, "assetType"));
    }
}
