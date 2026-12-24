using Models;

namespace Abstractions.Application;

/// <summary>
/// Reads consistent snapshots for HTTP and real-time clients.
/// </summary>
public interface IBoardReader
{
    /// <summary>
    /// Reads current state and either recent changes or the full chart window.
    /// </summary>
    /// <param name="history">
    /// Include the chart window when opening or reconnecting a client.
    /// </param>
    DemoSnapshot Read(bool history);
}
