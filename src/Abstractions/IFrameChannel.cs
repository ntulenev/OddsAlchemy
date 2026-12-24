using Models;

namespace Abstractions;

/// <summary>
/// Connects simulated publishers to the single pricing consumer.
/// </summary>
public interface IFrameChannel
{
    /// <summary>
    /// Enqueues a delivery tick with backpressure.
    /// </summary>
    /// <param name="frame">
    /// Arriving quotes and clock tick.
    /// </param>
    /// <param name="token">
    /// Host shutdown token.
    /// </param>
    ValueTask WriteAsync(Frame frame, CancellationToken token);

    /// <summary>
    /// Reads queued arrivals in order until shutdown.
    /// </summary>
    /// <param name="token">
    /// Host shutdown token.
    /// </param>
    IAsyncEnumerable<Frame> ReadAsync(CancellationToken token);
}
