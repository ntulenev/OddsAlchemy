namespace Models;

/// <summary>
/// Represents an individual normalized price with event and delivery times.
/// </summary>
/// <param name="Feed">
/// Provider publishing the price.
/// </param>
/// <param name="Key">
/// Match and market containing the outcome.
/// </param>
/// <param name="Outcome">
/// Zero-based position in the market.
/// </param>
/// <param name="Odds">
/// Decimal price including stake.
/// </param>
/// <param name="SourceTime">
/// Time of publication at the source.
/// </param>
/// <param name="ReceivedAt">
/// Arrival time after simulated network delay.
/// </param>
/// <param name="Sequence">
/// Source ordering for duplicate detection.
/// </param>
/// <param name="Suspended">
/// Whether the provider has withdrawn the outcome.
/// </param>
public sealed record Quote(
    FeedId Feed,
    MarketKey Key,
    int Outcome,
    decimal Odds,
    DateTimeOffset SourceTime,
    DateTimeOffset ReceivedAt,
    long Sequence,
    bool Suspended);
