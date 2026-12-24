namespace Models;

/// <summary>
/// Limits the number of independent sources created for one demo session.
/// </summary>
public sealed class SimulationOptions
{
    /// <summary>
    /// Number of feeds to simulate at startup.
    /// </summary>
    public int FeedCount { get; init; } = DEFAULT_COUNT;

    /// <summary>
    /// Largest profile set supported by the demo.
    /// </summary>
    public const int MAX_FEEDS = 8;

    private const int DEFAULT_COUNT = 3;
}
