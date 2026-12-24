using Abstractions;
using Abstractions.Application;

using Logic;
using Logic.Simulation;

using Models;

using OddsAlchemy.Realtime;
using OddsAlchemy.Workers;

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
        _ = services.AddSingleton<IBoardReader>(Session);
        _ = services.AddSingleton<IProviderService>(Session);
        _ = services.AddSingleton<IRuleService>(Session);
        _ = services.AddSingleton<IFrameProcessor>(Session);

        _ = services.AddSingleton<IDemoClock, DemoClock>();
        _ = services.AddSingleton<IMatchSimulation>(sp =>
            new MatchSimulation(sp.GetRequiredService<IDemoClock>().UtcNow,
                new Random()));
        _ = services.AddSingleton<IFrameChannel, FrameChannel>();
        _ = services.AddSingleton<IFrameReader>(Channel);
        _ = services.AddSingleton<IFrameWriter>(Channel);
        _ = services.AddHostedService<SyntheticOddsGenerator>();
        _ = services.AddHostedService<FeedSimulator>();
        _ = services.AddHostedService<BoardPublisher>();
    }

    private static IOddsEngine Session(IServiceProvider provider) =>
        provider.GetRequiredService<IOddsEngine>();

    private static IFrameChannel Channel(IServiceProvider provider) =>
        provider.GetRequiredService<IFrameChannel>();

    private const string SECTION = "Simulation";
}
