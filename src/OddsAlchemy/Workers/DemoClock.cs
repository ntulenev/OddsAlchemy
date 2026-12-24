using System.Runtime.CompilerServices;

namespace OddsAlchemy.Workers;

/// <summary>
/// Uses a separate periodic timer for each worker so consumers can run independently.
/// </summary>
internal sealed class DemoClock : IDemoClock
{
    /// <inheritdoc />
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    /// <inheritdoc />
    public async IAsyncEnumerable<DateTimeOffset> TicksAsync(TimeSpan interval,
        [EnumeratorCancellation] CancellationToken token)
    {
        using var timer = new PeriodicTimer(interval);
        while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
        {
            yield return UtcNow;
        }
    }
}
