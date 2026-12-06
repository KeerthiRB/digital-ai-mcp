using DigitalAi.Agility.Mcp.Core.Client;
using DigitalAi.Agility.Mcp.Core.Configuration;
using DigitalAi.Agility.Mcp.Core.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DigitalAi.Agility.Mcp.Core;

/// <summary>
/// Dependency injection registration helpers for the shared Digital.ai Agility MCP core library.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="AgilityOptions"/>, <see cref="IAgilityClient"/>, and <see cref="IAgilityScrumService"/>.
    /// Automatically applies AGILITY_* environment variable overrides after binding appsettings.json.
    /// </summary>
    public static IServiceCollection AddDigitalAiAgilityCore(
        this IServiceCollection services,
        IConfiguration? configuration = null,
        Action<AgilityOptions>? configure = null)
    {
        var optionsBuilder = services.AddOptions<AgilityOptions>();

        if (configuration is not null)
        {
            optionsBuilder.Bind(configuration.GetSection(AgilityOptions.SectionName));
        }

        optionsBuilder.PostConfigure(options =>
        {
            options.ApplyEnvironmentOverrides();
            configure?.Invoke(options);
        });

        services.TryAddSingleton<IAgilityTokenAccessor, DefaultAgilityTokenAccessor>();

        services.AddHttpClient<IAgilityClient, AgilityClient>((sp, httpClient) =>
        {
            var opts = sp.GetRequiredService<IOptionsMonitor<AgilityOptions>>().CurrentValue;
            httpClient.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds > 0 ? opts.TimeoutSeconds : 30);
        });

        services.TryAddTransient<IAgilityScrumService, AgilityScrumService>();
        return services;
    }
}
