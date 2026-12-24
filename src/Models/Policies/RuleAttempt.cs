namespace Models;

/// <summary>
/// A rule visited in order during an evaluation.
/// </summary>
/// <param name="Rule">
/// Settings used for this step.
/// </param>
/// <param name="Result">
/// Calculated market, or null when match conditions did not match.
/// </param>
/// <param name="Mismatch">
/// First failed condition for a skipped step.
/// </param>
public sealed record RuleAttempt(
    PricingRule Rule,
    MarketState? Result,
    string? Mismatch = null);
