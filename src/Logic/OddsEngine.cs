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
        _roster = new(options.Value.FeedCount);
        _history = new(_roster.Profiles);
        _policies = [.. Enum.GetValues<Market>()
            .Select(m => Recipe.CreateDefault(m, _roster.Profiles))];
    }

    /// <inheritdoc />
    public ImmutableArray<FeedProfile> Feeds
    {
        get
        {
            lock (_gate)
            {
                return _roster.Profiles;
            }
        }
    }

    /// <inheritdoc />
    public void Process(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        lock (_gate)
        {
            if (!frame.IsValid || _window is not null && frame.Time < _now)
            {
                return;
            }
            _now = frame.Time;
            if (_window is null || !frame.Window.HasSameFixtures(_window))
            {
                _book = new MarketBook();
                _markets = [];
                _history = new(_roster.Profiles);
            }
            _window = frame.Window;
            foreach (var quote in frame.Updates)
            {
                if (quote is not null && _roster.CanPublish(quote.Feed)
                    && frame.CanDeliver(quote)
                    && _book.Accept(quote))
                {
                    _history.Record(quote);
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
            return Snapshot(history);
        }
    }

    private DemoSnapshot Snapshot(bool history) =>
        new(_revision, _now, Window, _roster.Profiles, _policies, _markets,
            _history.Changes(_now, history), _history.Recent());

    /// <inheritdoc />
    public ImmutableArray<Comparison>? Preview(Recipe policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        lock (_gate)
        {
            if (!policy.Supports(_roster.Profiles))
            {
                return null;
            }
            var active = _policies[(int)policy.Market];
            return [.. Window.Fixtures.Select(f =>
            {
                var key = new MarketKey(f.Id, policy.Market);
                return new Comparison(_now, f, _roster.Profiles,
                    policy.Explain(f, _book, _roster.Profiles, _now),
                    active.Explain(f, _book, _roster.Profiles, _now),
                    _markets.First(m => m.Key == key));
            })];
        }
    }

    /// <inheritdoc />
    public DemoSnapshot? Apply(Recipe policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        lock (_gate)
        {
            if (!policy.Supports(_roster.Profiles))
            {
                return null;
            }
            _policies = _policies.SetItem((int)policy.Market, policy);
            Reprice();
            return Snapshot(false);
        }
    }

    /// <inheritdoc />
    public DemoSnapshot? Configure(FeedProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        lock (_gate)
        {
            if (!_roster.TryConfigure(profile))
            {
                return null;
            }
            Reprice();
            return Snapshot(false);
        }
    }

    /// <inheritdoc />
    public DemoSnapshot ResetProfiles()
    {
        lock (_gate)
        {
            _roster.Reset();
            Reprice();
            return Snapshot(false);
        }
    }

    private MatchWindow Window => _window
        ?? throw new InvalidOperationException("The schedule has not started.");

    private MarketState Evaluate(Fixture fixture, Recipe policy) =>
        policy.Evaluate(fixture, _book, _roster.Profiles, _now);

    private void Reprice()
    {
        var next = ImmutableArray.CreateBuilder<MarketState>();
        foreach (var fixture in Window.Fixtures)
        {
            foreach (var policy in _policies)
            {
                var state = Evaluate(fixture, policy);
                var last = _markets.Length == 0 ? null : _markets[next.Count];
                _history.Record(state, last, _now);
                next.Add(state);
            }
        }
        _markets = next.ToImmutable();
        _revision++;
    }

    private readonly Lock _gate = new();
    private MarketBook _book = new();
    private MatchWindow? _window;
    private BoardHistory _history;
    private readonly ProviderRoster _roster;
    private ImmutableArray<Recipe> _policies;
    private ImmutableArray<MarketState> _markets = [];
    private DateTimeOffset _now = DateTimeOffset.UnixEpoch;
    private long _revision;
}
