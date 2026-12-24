using System.Collections.Immutable;

using Abstractions.Application;

using Models;

namespace Abstractions;

/// <summary>
/// Internal simulation operations shared by the two background workers.
/// </summary>
public interface IOddsEngine : IDemo
{
    /// <summary>
    /// Current immutable provider profiles in identifier order.
    /// </summary>
    ImmutableArray<FeedProfile> Feeds { get; }

    /// <summary>
    /// Processes one arrival batch including time-based expiry.
    /// </summary>
    /// <param name="frame">
    /// Delivery tick from the shared scenario.
    /// </param>
    void Process(Frame frame);
}
