using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Point-in-time view shared by the API and live dashboard.
/// </summary>
/// <param name="Revision">
/// Monotonic session revision.
/// </param>
/// <param name="Time">
/// Latest processed clock tick.
/// </param>
/// <param name="Window">
/// Current fixture, upcoming schedule and most recent result.
/// </param>
/// <param name="Feeds">
/// Active simulator configuration.
/// </param>
/// <param name="Policies">
/// Rules in force for each market.
/// </param>
/// <param name="Markets">
/// Matched inputs and outputs.
/// </param>
/// <param name="Changes">
/// Output changes for the requested window.
/// </param>
/// <param name="Recent">
/// Most recent accepted input events.
/// </param>
public sealed record DemoSnapshot(
    long Revision,
    DateTimeOffset Time,
    MatchWindow Window,
    ImmutableArray<FeedProfile> Feeds,
    ImmutableArray<Recipe> Policies,
    ImmutableArray<MarketState> Markets,
    ImmutableArray<PriceChange> Changes,
    ImmutableArray<Quote> Recent);
