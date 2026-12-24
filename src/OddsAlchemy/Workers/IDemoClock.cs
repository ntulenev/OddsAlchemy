namespace OddsAlchemy.Workers;

/// <summary>
/// Shares the kickoff clock and timed updates across the host workers.
/// </summary>
internal interface IDemoClock
{
    /// <summary>
    /// Current UTC instant on the simulation clock.
    /// </summary>
    DateTimeOffset UtcNow { get; }

    /// <summary>
    /// Supplies a UTC timestamp on each timer tick until the host stops.
    /// </summary>
    /// <param name="interval">
    /// Cadence of one independent subscription.
    /// </param>
    /// <param name="token">
    /// Shutdown signal for the subscribing worker.
    /// </param>
    IAsyncEnumerable<DateTimeOffset> TicksAsync(TimeSpan interval,
        CancellationToken token);
}
