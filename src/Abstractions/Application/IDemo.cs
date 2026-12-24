using System.Collections.Immutable;

using Models;

namespace Abstractions.Application;

/// <summary>
/// Exposes a consistent view of this demo and its live controls.
/// </summary>
public interface IDemo
{
    /// <summary>
    /// Reads current state and either recent changes or the full chart window.
    /// </summary>
    /// <param name="history">
    /// Include the chart window when opening or reconnecting a client.
    /// </param>
    DemoSnapshot Read(bool history);

    /// <summary>
    /// Evaluates a draft against current inputs without changing published prices.
    /// </summary>
    /// <param name="policy">
    /// Candidate rule to evaluate for all fixtures.
    /// </param>
    ImmutableArray<Comparison>? Preview(Recipe policy);

    /// <summary>
    /// Atomically activates a validated market policy.
    /// </summary>
    /// <param name="policy">
    /// Proposed pricing and eligibility settings.
    /// </param>
    bool TryApply(Recipe policy);

    /// <summary>
    /// Changes an existing provider profile and reevaluates affected markets.
    /// </summary>
    /// <param name="profile">
    /// New delivery settings for the identified source.
    /// </param>
    bool TryConfigure(FeedProfile profile);

    /// <summary>
    /// Restores every simulated provider without changing market rules.
    /// </summary>
    void ResetProfiles();
}
