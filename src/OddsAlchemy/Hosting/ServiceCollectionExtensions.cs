using Abstractions;
using Abstractions.Application;

using Logic;
using Logic.Simulation;

using Models;

using OddsAlchemy.Realtime;

namespace OddsAlchemy.Hosting;

/// <summary>
/// Registers one isolated, volatile session for the entire process.
/// </summary>
internal static class ServiceCollectionExtensions
{
    /// <summary>
    /// Validates startup settings and connects simulation to real-time clients.
    /// </summary>
    /// <param name="services">
    /// Host service registrations.
    /// </param>
    /// <param name="configuration">
    /// Configuration available at the composition root.
    /// </param>
    internal static void AddDemo(this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        _ = services.AddOptions<SimulationOptions>()
            .Bind(configuration.GetSection(SECTION))
            .Validate(o => o.FeedCount is >= 1 and <= SimulationOptions.MAX_FEEDS,
                "FeedCount must be between 1 and 8.")
            .ValidateOnStart();

        _ = services.AddSignalR();
        _ = services.AddSingleton<IOddsEngine, OddsEngine>();
        _ = services.AddSingleton<IDemo>(sp => sp.GetRequiredService<IOddsEngine>());
        _ = services.AddSingleton<IFeedStream, FeedStream>();
        _ = services.AddHostedService<SyntheticOddsGenerator>();
        _ = services.AddHostedService<FeedSimulator>();
        _ = services.AddHostedService<BoardPublisher>();
    }

    private const string SECTION = "Simulation";
}
