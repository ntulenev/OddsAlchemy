using System.Collections.Immutable;

using Abstractions;

using Microsoft.Extensions.Options;

using Models;

namespace Logic;

/// <summary>
/// Owns the single in-memory session and publishes immutable snapshots.
/// </summary>
public sealed class OddsEngine : IOddsEngine
{
    /// <summary>
    /// Creates the configured sources and default policies.
    /// </summary>
    /// <param name="options">
    /// Validated startup settings for this process.
    /// </param>
    public OddsEngine(IOptions<SimulationOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _feeds = [.. Enumerable.Range(1, options.Value.FeedCount)
            .Select(i => FeedProfile.Create(new(i)))];
        _recent = _feeds.ToDictionary(f => f.Id, _ => new Queue<Quote>());
        _policies = [.. Enum.GetValues<Market>().Select(m =>
            new Recipe(m, [PricingRule.Create(m, _feeds)]))];
    }

    /// <inheritdoc />
    public ImmutableArray<FeedProfile> Feeds
    {
        get
        {
            lock (_gate)
            {
                return _feeds;
            }
        }
    }

    /// <inheritdoc />
    public void Process(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        lock (_gate)
        {
            _now = frame.Time;
            if (_window != frame.Window)
            {
                _window = frame.Window;
                _book = new MarketBook();
                _markets = [];
                _history.Clear();
                foreach (var queue in _recent.Values)
                {
                    queue.Clear();
                }
            }
            foreach (var quote in frame.Updates)
            {
                if (_book.Accept(quote))
                {
                    var events = _recent[quote.Feed];
                    events.Enqueue(quote);
                    if (events.Count > RECENT_PER_FEED)
                    {
                        _ = events.Dequeue();
                    }
                }
            }
            Reprice();
        }
    }

    /// <inheritdoc />
    public DemoSnapshot Read(bool history)
    {
        lock (_gate)
        {
            var changes = history ? _history : _history.Reverse()
                .TakeWhile(c => _now - c.Time <= _overlap).Reverse();
            return new(_revision, _now, Window, _feeds, _policies, _markets,
                [.. changes], [.. _recent.Values.SelectMany(q => q)
                    .OrderByDescending(q => q.ReceivedAt)]);
        }
    }

    /// <inheritdoc />
    public ImmutableArray<Comparison>? Preview(Recipe policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        lock (_gate)
        {
            if (!policy.IsValid(_feeds))
            {
                return null;
            }
            return [.. Window.Fixtures.Select(f =>
            {
                var draft = Evaluate(f, policy);
                var published = _markets.First(m => m.Key == draft.Key);
                return new Comparison(draft, published.Prices);
            })];
        }
    }

    /// <inheritdoc />
    public bool TryApply(Recipe policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        lock (_gate)
        {
            if (!policy.IsValid(_feeds))
            {
                return false;
            }
            _policies = _policies.SetItem((int)policy.Market, policy);
            Reprice();
            return true;
        }
    }

    /// <inheritdoc />
    public bool TryConfigure(FeedProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        lock (_gate)
        {
            int index = profile.Id.Value - 1;
            if (!profile.IsValid || index < 0 || index >= _feeds.Length
                || profile.Name != _feeds[index].Name)
            {
                return false;
            }
            _feeds = _feeds.SetItem(index, profile);
            Reprice();
            return true;
        }
    }

    /// <inheritdoc />
    public void ResetProfiles()
    {
        lock (_gate)
        {
            _feeds = [.. _feeds.Select(feed => FeedProfile.Create(feed.Id))];
            Reprice();
        }
    }

    private MatchWindow Window => _window
        ?? throw new InvalidOperationException("The schedule has not started.");

    private MarketState Evaluate(Fixture fixture, Recipe policy) =>
        policy.Evaluate(fixture, _book, _feeds, _now);

    private void Reprice()
    {
        var next = ImmutableArray.CreateBuilder<MarketState>();
        foreach (var fixture in Window.Fixtures)
        {
            foreach (var policy in _policies)
            {
                var state = Evaluate(fixture, policy);
                var last = _markets.Length == 0 ? null : _markets[next.Count];
                if (last is null || !state.Prices.SequenceEqual(last.Prices)
                    || !state.Selected.SequenceEqual(last.Selected))
                {
                    _history.Enqueue(new(state.Key, _now, state.Prices, state.Selected));
                }
                next.Add(state);
            }
        }
        while (_history.TryPeek(out var oldest) && _now - oldest.Time > _retention)
        {
            _ = _history.Dequeue();
        }
        _markets = next.ToImmutable();
        _revision++;
    }

    private const int RECENT_PER_FEED = 15;
    private static readonly TimeSpan _retention = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan _overlap = TimeSpan.FromSeconds(2);
    private readonly Lock _gate = new();
    private MarketBook _book = new();
    private MatchWindow? _window;
    private readonly Dictionary<FeedId, Queue<Quote>> _recent;
    private readonly Queue<PriceChange> _history = [];
    private ImmutableArray<FeedProfile> _feeds;
    private ImmutableArray<Recipe> _policies;
    private ImmutableArray<MarketState> _markets = [];
    private DateTimeOffset _now = DateTimeOffset.UnixEpoch;
    private long _revision;
}
