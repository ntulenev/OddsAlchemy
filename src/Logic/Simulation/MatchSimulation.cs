using System.Collections.Immutable;

using Models;

namespace Logic.Simulation;

/// <summary>
/// Drives every source from one schedule with independent publication clocks.
/// </summary>
public sealed class MatchSimulation
{
    /// <summary>
    /// Creates the shared timeline and the initial match schedule.
    /// </summary>
    /// <param name="start">
    /// The UTC instant of the first kickoff.
    /// </param>
    /// <param name="random">
    /// Generator used to plan simulated goals.
    /// </param>
    public MatchSimulation(DateTimeOffset start, Random random)
    {
        _schedule = new(start, random);
    }

    /// <summary>
    /// Generates a single arrival batch and advances every feed to the same window.
    /// </summary>
    /// <param name="now">
    /// Current simulation time.
    /// </param>
    /// <param name="feeds">
    /// Active source profiles for this tick.
    /// </param>
    public Frame Advance(DateTimeOffset now, ImmutableArray<FeedProfile> feeds)
    {
        var window = _schedule.Advance(now);
        var match = window.Fixtures[0];
        var score = match.ScoreAt(now);
        bool live = now >= match.Kickoff;
        bool refresh = match.Id != _active || score != _score || live != _live;
        if (refresh)
        {
            // A kickoff or goal publishes a complete opening snapshot. Delayed
            // packets from the previous score must never overwrite that snapshot.
            _pending.Clear();
            _next.Clear();
            _active = match.Id;
            _score = score;
            _live = live;
        }

        foreach (var feed in feeds)
        {
            if (feed.Paused || now < _next.GetValueOrDefault(feed.Id))
            {
                continue;
            }

            var interval = TimeSpan.FromMilliseconds(feed.IntervalMs);
            _next[feed.Id] = now + interval - Tick / JITTER_TOLERANCE;
            long sequence = _sequences.GetValueOrDefault(feed.Id) + 1;
            _sequences[feed.Id] = sequence;
            foreach (var fixture in window.Fixtures)
            {
                foreach (var market in _markets)
                {
                    Schedule(feed, fixture, market, sequence, now, refresh);
                }
            }
        }

        var arrivals = ImmutableArray.CreateBuilder<Quote>();
        while (_pending.TryPeek(out _, out var due) && due <= now)
        {
            arrivals.Add(_pending.Dequeue());
        }
        return new(now, window, arrivals.ToImmutable());
    }

    private void Schedule(FeedProfile feed, Fixture fixture, Market market,
        long sequence, DateTimeOffset now, bool refresh)
    {
        var key = new MarketKey(fixture.Id, market);
        var prices = MatchScenario.Prices(fixture, market, now, feed.Quality);
        int jitter = Math.Min(MAX_JITTER, feed.LatencyMs / JITTER_DIVISOR);
        int latency = feed.LatencyMs + Random.Shared.Next(-jitter, jitter + 1);
        var arrival = refresh ? now : now.AddMilliseconds(latency);
        for (int i = 0; i < prices.Length; i++)
        {
            if (refresh || !feed.Partial || i == sequence % prices.Length)
            {
                _pending.Enqueue(new(feed.Id, key, i, prices[i], now, arrival,
                    sequence, false), arrival);
            }
        }
    }

    /// <summary>
    /// Cadence for checking scheduled deliveries and expiry.
    /// </summary>
    public static TimeSpan Tick { get; } = TimeSpan.FromMilliseconds(125);

    private const int MAX_JITTER = 80;
    private const int JITTER_DIVISOR = 4;
    private const int JITTER_TOLERANCE = 2;
    private static readonly Market[] _markets = Enum.GetValues<Market>();
    private readonly MatchSchedule _schedule;
    private readonly PriorityQueue<Quote, DateTimeOffset> _pending = new();
    private readonly Dictionary<FeedId, DateTimeOffset> _next = [];
    private readonly Dictionary<FeedId, long> _sequences = [];
    private FixtureId _active;
    private Score _score;
    private bool _live;
}
