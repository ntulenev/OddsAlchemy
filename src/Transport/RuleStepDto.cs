using System.Collections.Immutable;

namespace Transport;

/// <summary>
/// One attempted rule, with input diagnostics for any failed fallback step.
/// </summary>
/// <param name="Rule">
/// Actual settings at the time of this evaluation.
/// </param>
/// <param name="Matched">
/// Whether the phase and match filters passed.
/// </param>
/// <param name="Rejected">
/// Inputs for matched rules that continued because of insufficient coverage.
/// </param>
/// <param name="Mismatch">
/// First failed condition when the engine skipped the rule.
/// </param>
public sealed record RuleStepDto(
    RuleDto Rule,
    bool Matched,
    ImmutableArray<InputDto> Rejected,
    string? Mismatch);
