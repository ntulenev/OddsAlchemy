namespace Models;

/// <summary>
/// Identifies one fixture within the current session.
/// </summary>
public readonly record struct FixtureId
{
    /// <summary>
    /// Creates a positive fixture identifier.
    /// </summary>
    /// <param name="value">
    /// One-based fixture number.
    /// </param>
    public FixtureId(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
        Value = value;
    }

    /// <summary>
    /// Number assigned by the simulator.
    /// </summary>
    public int Value { get; }
}
