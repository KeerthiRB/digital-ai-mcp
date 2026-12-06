using DigitalAi.Agility.Mcp.Core;
using DigitalAi.Agility.Mcp.Stdio.Runtime;
using MCPServer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
    .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables()
    .Build();

var services = new ServiceCollection();
services.AddLogging(logging =>
{
    logging.AddConfiguration(configuration.GetSection("Logging"));
    // CRITICAL for STDIO MCP: send all logs strictly to stderr so stdout stays pure JSON-RPC.
    logging.AddConsole(options =>
    {
        options.LogToStandardErrorThreshold = LogLevel.Trace;
    });
});
services.AddDigitalAiAgilityCore(configuration);

await using var serviceProvider = services.BuildServiceProvider();
ServiceLocator.Initialize(serviceProvider);

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

var server = new McpServerHost(
    typeof(ServiceLocator).Assembly,
    new McpServerOptions
    {
        ServerName = "digitalai-agility-scrum-stdio",
        ServerVersion = "1.0.0",
        ProtocolVersion = "2024-11-05"
    });

await server.RunAsync(cts.Token);
