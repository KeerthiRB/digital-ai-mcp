using DigitalAi.Agility.Mcp.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DigitalAi.Agility.Mcp.Stdio.Runtime;

/// <summary>
/// Holds the configured DI root for static Keerukee.MCPServer.Stdio tool, resource, and prompt handlers.
/// </summary>
public static class ServiceLocator
{
    private static IServiceProvider? _serviceProvider;

    public static void Initialize(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    public static IAgilityScrumService ScrumService
    {
        get
        {
            if (_serviceProvider is null)
            {
                throw new InvalidOperationException("STDIO MCP server services have not been initialized.");
            }

            return _serviceProvider.GetRequiredService<IAgilityScrumService>();
        }
    }
}
