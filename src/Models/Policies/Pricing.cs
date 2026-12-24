using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Selects whole source markets or blends their margin-free probabilities.
/// </summary>
internal static class Pricing
{
    /// <summary>
    /// Returns a suspended line when no complete eligible source remains.
    /// </summary>
    /// <param name="key">
    /// Exact market and fixture to publish.
    /// </param>
    /// <param name="policy">
    /// Validated rule for this market.
    /// </param>
    /// <param name="inputs">
    /// Ordered providers with eligibility already evaluated.
    /// </param>
    internal static MarketState Calculate(MarketKey key, PricingRule policy,
        ImmutableArray<SourceLine> inputs)
    {
        var eligible = inputs.Where(line => line.Exclusion is null).ToArray();
        if (eligible.Length < policy.MinSources)
        {
            return new(key, inputs, [], [],
                $"{eligible.Length} of {policy.MinSources} required feeds eligible.");
        }

        if (policy.Strategy == Strategy.Blend)
        {
            var blend = Blend(key, eligible, policy);
            return new(key, inputs, blend.Prices,
                [.. eligible.Select(line => line.Feed)],
                "Weighted average of normalized probabilities from eligible feeds.",
                Calculation: blend);
        }

        bool freshest = policy.Strategy == Strategy.Freshest;
        var selected = freshest ? eligible.MaxBy(line => line.Freshness)! : eligible[0];
        string reason = freshest ? "Freshest complete set of prices."
            : selected == inputs[0] ? "Highest priority feed meets all rules."
            : "Fallback to the next eligible feed in priority order.";
        var prices = selected.Quotes.Select(q => q.Odds).ToImmutableArray();
        PriceCalculation? calculation = null;
        if (policy.MarginPercent is { } margin)
        {
            decimal sum = prices.Sum(p => 1 / p);
            calculation = Adjust([.. prices.Select(p => sum * p)], margin);
            prices = calculation.Prices;
        }
        return new(key, inputs, prices,
            [selected.Feed], reason, Calculation: calculation);
    }

    private static PriceCalculation Blend(MarketKey key,
        IEnumerable<SourceLine> eligible, PricingRule policy)
    {
        var totals = new decimal[key.Size];
        decimal weightSum = 0;
        foreach (var input in eligible)
        {
            int weight = policy.Sources.First(s => s.Feed == input.Feed).Weight;
            decimal overround = input.Quotes.Sum(q => 1 / q.Odds);
            foreach (var quote in input.Quotes)
            {
                totals[quote.Outcome] += weight / (quote.Odds * overround);
            }
            weightSum += weight;
        }
        return Adjust([.. totals.Select(p => weightSum / p)], policy.MarginPercent ?? 0);
    }

    private static PriceCalculation Adjust(ImmutableArray<decimal> fair, decimal margin)
    {
        decimal factor = 1 + margin / PERCENT;
        var adjusted = fair.Select(p => p / factor).ToImmutableArray();
        return new(fair, adjusted, [.. adjusted.Select(p =>
            Math.Max(MIN_PRICE, decimal.Round(p, PRICE_PRECISION)))]);
    }

    private const decimal PERCENT = 100;
    private const decimal MIN_PRICE = 1.01m;
    private const int PRICE_PRECISION = 2;
}
