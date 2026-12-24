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
    /// Returns the committed board, or null if the provider roster differs.
    /// </summary>
    /// <param name="policy">
    /// Proposed pricing and eligibility settings.
    /// </param>
    DemoSnapshot? Apply(Recipe policy);
}
