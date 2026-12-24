using Models;

namespace Transport;

/// <summary>
/// An individual normalized provider event.
/// </summary>
/// <param name="Feed">
/// Source number.
/// </param>
/// <param name="Fixture">
/// Match number.
/// </param>
/// <param name="Market">
/// Market identifier.
/// </param>
/// <param name="Outcome">
/// Index in the market.
/// </param>
/// <param name="Odds">
/// Decimal price.
/// </param>
/// <param name="Source">
/// Publication time in Unix milliseconds.
/// </param>
/// <param name="Arrival">
/// Arrival time in Unix milliseconds.
/// </param>
/// <param name="Sequence">
/// Source sequence number.
/// </param>
/// <param name="Suspended">
/// Provider suspension flag.
/// </param>
public sealed record TickDto(
    int Feed,
    int Fixture,
    string Market,
    int Outcome,
    decimal Odds,
    long Source,
    long Arrival,
    long Sequence,
    bool Suspended)
{
    /// <summary>
    /// Projects the accepted event onto the wire format.
    /// </summary>
    /// <param name="quote">
    /// Normalized input event.
    /// </param>
    public static TickDto FromDomain(Quote quote)
    {
        ArgumentNullException.ThrowIfNull(quote);
        return new(quote.Feed.Value, quote.Key.Fixture.Value,
            quote.Key.Market.ToString(), quote.Outcome, quote.Odds,
            quote.SourceTime.ToUnixTimeMilliseconds(),
            quote.ReceivedAt.ToUnixTimeMilliseconds(), quote.Sequence, quote.Suspended);
    }
}
