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
    RuleDto[] Rules)
{
    /// <summary>
    /// Rejects unknown names, missing steps and malformed nested input.
    /// </summary>
    public Recipe? ToDomain()
    {
        if (!Enum.TryParse<Market>(Market, out var market) || market.ToString() != Market
            || Rules is not { Length: > 0 and <= Recipe.MAX_RULES })
        {
            return null;
        }
        var steps = new List<Policy>();
        foreach (var item in Rules)
        {
            if (item?.ToDomain(market) is not { } step)
            {
                return null;
            }
            steps.Add(step);
        }
        return new(market, [.. steps]);
    }
}
