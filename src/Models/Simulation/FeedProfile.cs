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
/// Time between source publications.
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
public sealed record FeedProfile(
    FeedId Id,
    string Name,
    int LatencyMs,
    int IntervalMs,
    int Quality,
    bool Partial,
    bool Paused)
{
    /// <summary>
    /// Tests the limits shared by simulator controls and the delivery queue.
    /// </summary>
    public bool IsValid => LatencyMs is >= 0 and <= MAX_LATENCY
        && IntervalMs is >= MIN_INTERVAL and <= MAX_INTERVAL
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

    private const int MAX_LATENCY = 10000;
    private const int MIN_INTERVAL = 250;
    private const int MAX_INTERVAL = 5000;
}
