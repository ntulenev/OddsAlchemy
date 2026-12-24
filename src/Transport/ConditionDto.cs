namespace Transport;

/// <summary>
/// Visual match conditions for an optional rule branch.
/// </summary>
/// <param name="Live">
/// Whether this step targets in-play matches.
/// </param>
/// <param name="League">
/// Optional competition filter.
/// </param>
/// <param name="FromMinute">
/// Inclusive lower minute.
/// </param>
/// <param name="ToMinute">
/// Exclusive upper minute.
/// </param>
/// <param name="MinGoals">
/// Combined goals threshold.
/// </param>
/// <param name="Score">
/// Score relationship.
/// </param>
public sealed record ConditionDto(
    bool Live,
    string? League,
    int FromMinute,
    int ToMinute,
    int MinGoals,
    string Score);
