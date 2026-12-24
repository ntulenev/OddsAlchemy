using Abstractions;

namespace OddsAlchemy.Workers;

/// <summary>
/// Feeds scheduled football prices to the in-memory channel until host shutdown.
/// </summary>
internal sealed class FeedSimulator : BackgroundService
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
    /// <param name="simulation">
    /// Shared timeline and simulated quote delivery.
    /// </param>
    /// <param name="clock">
    /// Host clock for live delivery ticks.
    /// </param>
    /// <param name="logger">
    /// Host diagnostics for the simulated publishers.
    /// </param>
    public FeedSimulator(IFrameProcessor engine, IFrameChannel stream,
        IMatchSimulation simulation, TimeProvider clock, ILogger<FeedSimulator> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(clock);
        _simulation = simulation;
        _clock = clock;
        _logger = logger;
        _engine = engine;
        _stream = stream;
    }

    /// <inheritdoc />
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        var kickoff = _simulation.Kickoff;
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Starting {Count} feeds at {Kickoff}",
                _engine.Feeds.Length, kickoff);
        }
        // Pre-roll completes before the HTTP server accepts its first request.
        for (var now = kickoff - _warmup; now <= kickoff; now += _simulation.Tick)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _engine.Process(_simulation.Advance(now, _engine.Feeds));
        }
        return base.StartAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_simulation.Tick, _clock);
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            var frame = _simulation.Advance(_clock.GetUtcNow(), _engine.Feeds);
            await _stream.WriteAsync(frame, stoppingToken).ConfigureAwait(false);
        }
    }

    private static readonly TimeSpan _warmup = TimeSpan.FromSeconds(125);
    private readonly ILogger<FeedSimulator> _logger;
    private readonly IFrameProcessor _engine;
    private readonly IFrameChannel _stream;
    private readonly IMatchSimulation _simulation;
    private readonly TimeProvider _clock;
}
