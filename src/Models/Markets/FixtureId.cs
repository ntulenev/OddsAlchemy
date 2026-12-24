namespace Models;

/// <summary>
/// Identifies one match shared by all simulated providers.
/// </summary>
/// <param name="Value">
/// Stable match number.
/// </param>
public readonly record struct FixtureId(
    int Value);
