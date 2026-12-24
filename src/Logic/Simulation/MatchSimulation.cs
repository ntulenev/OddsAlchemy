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
        if (match.Id != _active || live != _live)
        {
            // The book opens a new window at kickoff, including the next two games.
            _pending.Clear();
            _publications.Clear();
            _active = match.Id;
            _live = live;
        }
        bool goal = score != _score;
        if (goal)
        {
            _score = score;
            _scoreChangedAt = now;
        }

        foreach (var feed in feeds)
        {
            foreach (var fixture in window.Fixtures)
            {
                Publish(feed, fixture, now, goal && fixture.Id == match.Id);
            }
        }

        var arrivals = ImmutableArray.CreateBuilder<Quote>();
        while (_pending.TryPeek(out _, out var due) && due <= now)
        {
            var quote = _pending.Dequeue();
            // A goal invalidates in-flight live prices only.
            if (quote.Key.Fixture != match.Id || quote.SourceTime >= _scoreChangedAt)
            {
                arrivals.Add(quote);
            }
        }
        return new(now, window, arrivals.ToImmutable());
    }

    private void Publish(FeedProfile feed, Fixture fixture, DateTimeOffset now,
        bool goal)
    {
        var key = (feed.Id, fixture.Id);
        if (feed.Paused)
        {
            _ = _publications.Remove(key);
            return;
        }

        bool upcoming = now < fixture.Kickoff;
        var interval = upcoming
            ? TimeSpan.FromSeconds(feed.PreMatchIntervalSeconds)
            : TimeSpan.FromMilliseconds(feed.IntervalMs) - Tick / JITTER_TOLERANCE;
        bool opening = !_publications.TryGetValue(key, out var last) || goal;
        if (!opening && now < last.At + interval)
        {
            return;
        }

        // Rotate partial prices per fixture, independently of other publications.
        long rotation = opening ? 0 : last.Rotation + 1;
        _publications[key] = (now, rotation);
        long sequence = _sequences.GetValueOrDefault(feed.Id) + 1;
        _sequences[feed.Id] = sequence;
        foreach (var market in _markets)
        {
            Schedule(feed, fixture, market, sequence, now, opening, rotation);
        }
    }

    private void Schedule(FeedProfile feed, Fixture fixture, Market market,
        long sequence, DateTimeOffset now, bool refresh, long rotation)
    {
        var key = new MarketKey(fixture.Id, market);
        var prices = MatchScenario.Prices(fixture, market, now, feed.Quality);
        int jitter = Math.Min(MAX_JITTER, feed.LatencyMs / JITTER_DIVISOR);
        int latency = feed.LatencyMs + Random.Shared.Next(-jitter, jitter + 1);
        var arrival = refresh ? now : now.AddMilliseconds(latency);
        for (int i = 0; i < prices.Length; i++)
        {
            if (refresh || !feed.Partial || i == rotation % prices.Length)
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
    private readonly Dictionary<(FeedId, FixtureId),
        (DateTimeOffset At, long Rotation)> _publications = [];
    private readonly Dictionary<FeedId, long> _sequences = [];
    private FixtureId _active;
    private Score _score;
    private DateTimeOffset _scoreChangedAt;
    private bool _live;
}
