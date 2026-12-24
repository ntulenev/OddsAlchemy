using Abstractions;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Logic.Simulation;

/// <summary>
/// Feeds scheduled football prices to the in-memory channel until host shutdown.
/// </summary>
public sealed class FeedSimulator : BackgroundService
{
    /// <summary>
    /// Connects the scenario to live profiles and the bounded input stream.
    /// </summary>
    /// <param name="engine">
    /// Source settings for this session.
    /// </param>
    /// <param name="stream">
    /// Destination for normalized outcomes.
    /// </param>
    /// <param name="logger">
    /// Host diagnostics for the simulated publishers.
    /// </param>
    public FeedSimulator(IOddsEngine engine, IFeedStream stream,
        ILogger<FeedSimulator> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(stream);
        _logger = logger;
        _engine = engine;
        _stream = stream;
    }

    /// <inheritdoc />
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        var kickoff = DateTimeOffset.UtcNow;
        _simulation = new(kickoff, Random.Shared);
        _logger.LogInformation("Starting {Count} feeds at {Kickoff}",
            _engine.Feeds.Length, kickoff);
        // Pre-roll completes before the HTTP server accepts its first request.
        for (var now = kickoff - _warmup; now <= kickoff; now += MatchSimulation.Tick)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _engine.Process(_simulation.Advance(now, _engine.Feeds));
        }
        return base.StartAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(MatchSimulation.Tick);
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            var frame = _simulation!.Advance(DateTimeOffset.UtcNow, _engine.Feeds);
            await _stream.WriteAsync(frame, stoppingToken).ConfigureAwait(false);
        }
    }

    private static readonly TimeSpan _warmup = TimeSpan.FromSeconds(125);
    private readonly ILogger<FeedSimulator> _logger;
    private readonly IOddsEngine _engine;
    private readonly IFeedStream _stream;
    private MatchSimulation? _simulation;
}
