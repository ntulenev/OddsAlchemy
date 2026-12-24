using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Groups arrivals and advances expiry even during complete outages.
/// </summary>
/// <param name="Time">
/// Simulation time at delivery.
/// </param>
/// <param name="Window">
/// Schedule visible to all simulated feeds at delivery.
/// </param>
/// <param name="Updates">
/// Newly delivered outcomes in arrival order.
/// </param>
public sealed record Frame(
    DateTimeOffset Time,
    MatchWindow Window,
    ImmutableArray<Quote> Updates)
{
    /// <summary>
    /// A frame must contain a complete schedule and an initialized arrival batch.
    /// </summary>
    public bool IsValid =>
        Window is not null && Window.Covers(Time) && !Updates.IsDefault;

    /// <summary>
    /// Filters future arrivals, retired matches and prices for an earlier score.
    /// </summary>
    /// <param name="quote">
    /// Arrival to check against the frame clock and visible fixtures.
    /// </param>
    public bool CanDeliver(Quote quote)
    {
        ArgumentNullException.ThrowIfNull(quote);
        if (quote.ReceivedAt > Time)
        {
            return false;
        }
        var fixture = Window.Fixtures.FirstOrDefault(f => f.Id == quote.Key.Fixture);
        return fixture is not null && (fixture.CurrentScoreSince(Time) is not { } since
            || quote.SourceTime >= since);
    }
}
