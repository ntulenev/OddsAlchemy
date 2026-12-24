using Abstractions;

namespace OddsAlchemy.Workers;

/// <summary>
/// Serializes arrivals and expiry ticks through the pricing engine.
/// </summary>
internal sealed class SyntheticOddsGenerator : BackgroundService
{
    /// <summary>
    /// Wires the single pricing consumer to the simulator.
    /// </summary>
    /// <param name="engine">
    /// Session that owns current prices.
    /// </param>
    /// <param name="stream">
    /// Ordered delivery channel.
    /// </param>
    /// <param name="logger">
    /// Configured host diagnostics.
    /// </param>
    public SyntheticOddsGenerator(IFrameProcessor engine, IFrameChannel stream,
        ILogger<SyntheticOddsGenerator> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(stream);
        _engine = engine;
        _stream = stream;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Synthetic odds generator started");
        await foreach (var frame in _stream.ReadAsync(stoppingToken)
            .ConfigureAwait(false))
        {
            _engine.Process(frame);
        }
    }

    private readonly IFrameProcessor _engine;
    private readonly IFrameChannel _stream;
    private readonly ILogger<SyntheticOddsGenerator> _logger;
}
