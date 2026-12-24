using System.Collections.Immutable;

using Models;

namespace Transport;

/// <summary>
/// Ordered decisions and intermediate prices for one market result.
/// </summary>
/// <param name="Steps">
/// All visited rules including condition misses and coverage failures.
/// </param>
/// <param name="FairPrices">
/// Margin-free decimal odds when the line was recalculated.
/// </param>
/// <param name="BeforeRounding">
/// Adjusted decimal odds before rounding or the price floor.
/// </param>
public sealed record TraceDto(
    ImmutableArray<RuleStepDto> Steps,
    ImmutableArray<decimal> FairPrices,
    ImmutableArray<decimal> BeforeRounding)
{
    /// <summary>
    /// Maps the engine path without repeating the final line or redoing pricing.
    /// </summary>
    /// <param name="attempts">
    /// Ordered rule visits ending in a price or suspension.
    /// </param>
    internal static TraceDto FromDomain(ImmutableArray<RuleAttempt> attempts)
    {
        var calculation = attempts[^1].Result?.Calculation;
        var steps = attempts.Select((step, index) =>
            new RuleStepDto(RuleDto.FromDomain(step.Rule), step.Result is not null,
                index < attempts.Length - 1 && step.Result is { } result
                    ? [.. result.Inputs.Select(InputDto.FromDomain)] : [],
                step.Mismatch));
        return new([.. steps], calculation?.FairPrices ?? [],
            calculation?.BeforeRounding ?? []);
    }
}
