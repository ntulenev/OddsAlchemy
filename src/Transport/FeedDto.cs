using Models;

namespace Transport;

/// <summary>
/// Delivery settings visible in the simulator.
/// </summary>
/// <param name="Id">
/// Source number.
/// </param>
/// <param name="Name">
/// Read-only display name.
/// </param>
/// <param name="LatencyMs">
/// Base latency in milliseconds.
/// </param>
/// <param name="IntervalMs">
/// Milliseconds between live updates.
/// </param>
/// <param name="Quality">
/// Source quality score.
/// </param>
/// <param name="Partial">
/// Publish outcomes individually.
/// </param>
/// <param name="Paused">
/// Simulate a source outage.
/// </param>
/// <param name="PreMatchIntervalSeconds">
/// Seconds between updates for upcoming matches.
/// </param>
public sealed record FeedDto(
    int Id,
    string Name,
    int LatencyMs,
    int IntervalMs,
    int Quality,
    bool Partial,
    bool Paused,
    int PreMatchIntervalSeconds = FeedProfile.DEFAULT_PRE_MATCH_SECONDS)
{
    /// <summary>
    /// Checks provider identity and validates the requested settings together.
    /// </summary>
    public FeedProfile? ToDomain()
    {
        if (Id is <= 0 or > SimulationOptions.MAX_FEEDS)
        {
            return null;
        }
        var provider = FeedProfile.Create(new(Id));
        return provider.Name == Name
            ? provider.WithSettings(LatencyMs, IntervalMs, PreMatchIntervalSeconds,
                Quality, Partial, Paused)
            : null;
    }

    /// <summary>
    /// Projects validated settings for the setup form.
    /// </summary>
    /// <param name="provider">
    /// Current delivery profile.
    /// </param>
    public static FeedDto FromDomain(FeedProfile provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        return new(provider.Id.Value, provider.Name, provider.LatencyMs,
            provider.IntervalMs, provider.Quality, provider.Partial, provider.Paused,
            provider.PreMatchIntervalSeconds);
    }
}
