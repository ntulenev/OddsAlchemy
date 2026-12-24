using System.Collections.Immutable;

using Models;

namespace Abstractions;

/// <summary>
/// Produces a consistent, time-ordered stream of simulated prices.
/// </summary>
public interface IMatchSimulation
{
    /// <summary>
    /// First kickoff in the shared schedule.
    /// </summary>
    DateTimeOffset Kickoff { get; }

    /// <summary>
    /// Interval between delivery and expiry checks.
    /// </summary>
    TimeSpan Tick { get; }

    /// <summary>
    /// Generates a single arrival batch and advances every feed to the same window.
    /// </summary>
    /// <param name="now">
    /// Current simulation time.
    /// </param>
    /// <param name="feeds">
    /// Active source profiles for this tick.
    /// </param>
    Frame Advance(DateTimeOffset now, ImmutableArray<FeedProfile> feeds);
}
