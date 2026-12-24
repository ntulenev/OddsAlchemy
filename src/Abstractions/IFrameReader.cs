using Models;

namespace Abstractions;

/// <summary>
/// Consumes incoming frames in publication order.
/// </summary>
public interface IFrameReader
{
    /// <summary>
    /// Reads queued arrivals in order until shutdown.
    /// </summary>
    /// <param name="token">
    /// Host shutdown token.
    /// </param>
    IAsyncEnumerable<Frame> ReadAsync(CancellationToken token);
}
