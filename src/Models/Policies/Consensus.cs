using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Identifies divergent providers using margin-free probabilities.
/// </summary>
internal static class Consensus
{
    /// <summary>
    /// Rejects a complete source if any outcome is too far from the median.
    /// </summary>
    /// <param name="inputs">
    /// Latest provider lines including prior exclusions.
    /// </param>
    /// <param name="limit">
    /// Maximum absolute distance in percentage points, or null to disable.
    /// </param>
    internal static ImmutableArray<SourceLine> Filter(
        ImmutableArray<SourceLine> inputs, decimal? limit)
    {
        if (limit is null)
        {
            return inputs;
        }
        var eligible = inputs.Where(line => line.Exclusion is null).ToArray();
        if (eligible.Length < QUORUM)
        {
            return inputs;
        }

        var probabilities = eligible.ToDictionary(line => line.Feed, Probabilities);
        var middle = new decimal[eligible[0].Quotes.Length];
        for (int i = 0; i < middle.Length; i++)
        {
            var values = probabilities.Values.Select(p => p[i]).Order().ToArray();
            int half = values.Length / HALF;
            middle[i] = (values[half] + values[(values.Length - 1) / HALF]) / HALF;
        }

        return [.. inputs.Select(line =>
        {
            if (!probabilities.TryGetValue(line.Feed, out var values))
            {
                return line;
            }
            decimal deviation = values.Select((v, i) => Math.Abs(v - middle[i])).Max();
            return line with
            {
                Deviation = deviation,
                Exclusion = deviation > limit.Value ? "Deviation" : null
            };
        })];
    }

    private static decimal[] Probabilities(SourceLine line)
    {
        decimal sum = line.Quotes.Sum(q => 1 / q.Odds);
        return [.. line.Quotes.Select(q => PERCENT / (sum * q.Odds))];
    }

    private const int QUORUM = 3;
    private const int HALF = 2;
    private const decimal PERCENT = 100;
}
