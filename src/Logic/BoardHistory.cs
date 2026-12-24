using System.Collections.Immutable;

using Models;

namespace Logic;

/// <summary>
/// Retains accepted inputs and output changes for one active fixture window.
/// </summary>
internal sealed class BoardHistory
{
    /// <summary>
    /// Starts an empty journal for the current schedule window.
    /// </summary>
    /// <param name="providers">
    /// Sources that can contribute to this session.
    /// </param>
    internal BoardHistory(ImmutableArray<FeedProfile> providers)
    {
        _recent = providers.ToDictionary(f => f.Id, _ => new Queue<Quote>());
    }

    /// <summary>
    /// Retains a bounded sample per provider so slower feeds remain visible.
    /// </summary>
    /// <param name="quote">
    /// Input accepted by the current book.
    /// </param>
    internal void Record(Quote quote)
    {
        var events = _recent[quote.Feed];
        events.Enqueue(quote);
        if (events.Count > RECENT_PER_FEED)
        {
            _ = events.Dequeue();
        }
    }

    /// <summary>
    /// Tracks changes in price or attribution and expires old history on quiet ticks.
    /// </summary>
    /// <param name="state">
    /// Current output line.
    /// </param>
    /// <param name="last">
    /// Previous output for the same market, if available.
    /// </param>
    /// <param name="now">
    /// Current session time.
    /// </param>
    internal void Record(MarketState state, MarketState? last, DateTimeOffset now)
    {
        if (last is null || !state.Prices.SequenceEqual(last.Prices)
            || !state.Selected.SequenceEqual(last.Selected))
        {
            _changes.Enqueue(new(state.Key, now, state.Prices, state.Selected));
        }
        while (_changes.TryPeek(out var oldest) && now - oldest.Time > _retention)
        {
            _ = _changes.Dequeue();
        }
    }

    /// <summary>
    /// Returns accepted inputs newest first.
    /// </summary>
    internal ImmutableArray<Quote> Recent() =>
        [.. _recent.Values.SelectMany(q => q).OrderByDescending(q => q.ReceivedAt)];

    /// <summary>
    /// Reads the full chart window or the overlapping real-time update.
    /// </summary>
    /// <param name="now">
    /// Current session time.
    /// </param>
    /// <param name="full">
    /// Include the full retained chart when loading or reconnecting.
    /// </param>
    internal ImmutableArray<PriceChange> Changes(DateTimeOffset now, bool full) =>
        full ? [.. _changes] : [.. _changes.Reverse()
            .TakeWhile(c => now - c.Time <= _overlap).Reverse()];

    private const int RECENT_PER_FEED = 15;
    private static readonly TimeSpan _retention = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan _overlap = TimeSpan.FromSeconds(2);
    private readonly Dictionary<FeedId, Queue<Quote>> _recent;
    private readonly Queue<PriceChange> _changes = [];
}
