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
    ImmutableArray<Quote> Updates);
