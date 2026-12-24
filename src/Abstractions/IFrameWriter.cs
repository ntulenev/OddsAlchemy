using Models;

namespace Abstractions;

/// <summary>
/// Publishes simulation frames to the pricing worker.
/// </summary>
public interface IFrameWriter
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
}
