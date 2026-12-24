using System.Collections.Immutable;

using Models;

namespace Transport;

/// <summary>
/// One complete market draft for preview or atomic activation.
/// </summary>
/// <param name="Market">
/// Market code including the exact goal line.
/// </param>
/// <param name="Rules">
/// Conditional branches followed by the default.
/// </param>
public sealed record RecipeDto(
    string Market,
    ImmutableArray<RuleDto> Rules)
{
    /// <summary>
    /// Rejects unknown names, missing steps and malformed nested input.
    /// </summary>
    public Recipe? ToDomain()
    {
        if (!Enum.TryParse<Market>(Market, out var market) || market.ToString() != Market
            || Rules.IsDefaultOrEmpty || Rules.Length > Recipe.MAX_RULES)
        {
            return null;
        }
        var steps = new List<PricingRule>();
        foreach (var item in Rules)
        {
            if (item?.ToDomain(market) is not { } step)
            {
                return null;
            }
            steps.Add(step);
        }
        return Recipe.TryCreate(market, [.. steps]);
    }

    /// <summary>
    /// Exposes the current market recipe in draft format.
    /// </summary>
    /// <param name="recipe">
    /// Validated market rules.
    /// </param>
    public static RecipeDto FromDomain(Recipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return new(recipe.Market.ToString(),
            [.. recipe.Rules.Select(RuleDto.FromDomain)]);
    }
}
