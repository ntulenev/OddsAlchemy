using System.Collections.Immutable;

using Models;

namespace Abstractions.Application;

/// <summary>
/// Previews and publishes the rules for a single market.
/// </summary>
public interface IRuleService
{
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
}
