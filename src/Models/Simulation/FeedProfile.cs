namespace Models;

/// <summary>
/// Defines delivery and pricing characteristics for one simulated source.
/// </summary>
public sealed record FeedProfile
{
    private FeedProfile(FeedId id, string name, int latencyMs, int intervalMs,
        int quality, bool partial)
    {
        Id = id;
        Name = name;
        LatencyMs = latencyMs;
        IntervalMs = intervalMs;
        Quality = quality;
        Partial = partial;
    }

    /// <summary>
    /// Stable source identifier.
    /// </summary>
    public FeedId Id { get; }

    /// <summary>
    /// Canonical provider name assigned at creation.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Base delivery delay before jitter.
    /// </summary>
    public int LatencyMs { get; private init; }

    /// <summary>
    /// Milliseconds between live publications.
    /// </summary>
    public int IntervalMs { get; private init; }

    /// <summary>
    /// Seconds between publications before kickoff.
    /// </summary>
    public int PreMatchIntervalSeconds { get; private init; }
        = DEFAULT_PRE_MATCH_SECONDS;

    /// <summary>
    /// Score used for eligibility and pricing noise.
    /// </summary>
    public int Quality { get; private init; }

    /// <summary>
    /// Whether to rotate individual outcomes.
    /// </summary>
    public bool Partial { get; private init; }

    /// <summary>
    /// Whether an outage is being simulated.
    /// </summary>
    public bool Paused { get; init; }

    /// <summary>
    /// Produces a validated replacement without changing source identity.
    /// </summary>
    /// <param name="latencyMs">
    /// Base delivery delay before jitter.
    /// </param>
    /// <param name="intervalMs">
    /// Time between live updates in milliseconds.
    /// </param>
    /// <param name="preMatchIntervalSeconds">
    /// Time between upcoming match updates in seconds.
    /// </param>
    /// <param name="quality">
    /// Source quality score.
    /// </param>
    /// <param name="partial">
    /// Publish a single outcome at a time.
    /// </param>
    /// <param name="paused">
    /// Stop the provider until resumed.
    /// </param>
    public FeedProfile? WithSettings(int latencyMs, int intervalMs,
        int preMatchIntervalSeconds, int quality, bool partial, bool paused)
    {
        if (latencyMs is < 0 or > MAX_LATENCY
            || intervalMs is < MIN_INTERVAL or > MAX_INTERVAL
            || preMatchIntervalSeconds is < 1 or > MAX_PRE_MATCH_SECONDS
            || quality is < 0 or > MAX_QUALITY)
        {
            return null;
        }
        return this with
        {
            LatencyMs = latencyMs,
            IntervalMs = intervalMs,
            PreMatchIntervalSeconds = preMatchIntervalSeconds,
            Quality = quality,
            Partial = partial,
            Paused = paused
        };
    }

    /// <summary>
    /// Creates contrasting delivery profiles in priority order.
    /// </summary>
    /// <param name="id">
    /// One-based source identifier.
    /// </param>
    public static FeedProfile Create(FeedId id) => id.Value switch
    {
        <= 0 => throw new ArgumentOutOfRangeException(nameof(id)),
        1 => new(id, "Atlas", 85, 750, 98, false),
        2 => new(id, "Beacon", 420, 1000, 94, false),
        3 => new(id, "Cascade", 180, 500, 78, true),
        _ => new(id, $"Feed {id.Value}", 250, 1000, 90, false)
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
