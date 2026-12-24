namespace Models;

/// <summary>
/// Defines delivery and pricing characteristics for one simulated source.
/// </summary>
/// <param name="Id">
/// Stable source identifier.
/// </param>
/// <param name="Name">
/// Display name of this provider.
/// </param>
/// <param name="LatencyMs">
/// Base delay before jitter is applied.
/// </param>
/// <param name="IntervalMs">
/// Milliseconds between live publications.
/// </param>
/// <param name="Quality">
/// Quality score used to filter sources and scale pricing noise.
/// </param>
/// <param name="Partial">
/// Whether to publish individual outcomes in rotation.
/// </param>
/// <param name="Paused">
/// Whether an outage is being simulated.
/// </param>
/// <param name="PreMatchIntervalSeconds">
/// Seconds between publications for upcoming matches.
/// </param>
public sealed record FeedProfile(
    FeedId Id,
    string Name,
    int LatencyMs,
    int IntervalMs,
    int Quality,
    bool Partial,
    bool Paused,
    int PreMatchIntervalSeconds = FeedProfile.DEFAULT_PRE_MATCH_SECONDS)
{
    /// <summary>
    /// Tests the limits shared by simulator controls and the delivery queue.
    /// </summary>
    public bool IsValid => LatencyMs is >= 0 and <= MAX_LATENCY
        && IntervalMs is >= MIN_INTERVAL and <= MAX_INTERVAL
        && PreMatchIntervalSeconds is >= 1 and <= MAX_PRE_MATCH_SECONDS
        && Quality is >= 0 and <= MAX_QUALITY;

    /// <summary>
    /// Creates contrasting delivery profiles in priority order.
    /// </summary>
    /// <param name="id">
    /// One-based source identifier.
    /// </param>
    public static FeedProfile Create(FeedId id) => id.Value switch
    {
        1 => new(id, "Atlas", 85, 750, 98, false, false),
        2 => new(id, "Beacon", 420, 1000, 94, false, false),
        3 => new(id, "Cascade", 180, 500, 78, true, false),
        _ => new(id, $"Feed {id.Value}", 250, 1000, 90, false, false)
    };

    /// <summary>
    /// Highest quality score, corresponding to zero added noise.
    /// </summary>
    public const int MAX_QUALITY = 100;

    /// <summary>
    /// Default time between updates before kickoff, in seconds.
    /// </summary>
    public const int DEFAULT_PRE_MATCH_SECONDS = 30;

    private const int MAX_PRE_MATCH_SECONDS = 600;
    private const int MAX_LATENCY = 10000;
    private const int MIN_INTERVAL = 250;
    private const int MAX_INTERVAL = 5000;
}
