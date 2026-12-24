namespace Models;

/// <summary>
/// Identifies one provider within the current session.
/// </summary>
public readonly record struct FeedId
{
    /// <summary>
    /// Creates a positive provider identifier.
    /// </summary>
    /// <param name="value">
    /// One-based provider number.
    /// </param>
    public FeedId(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
        Value = value;
    }

    /// <summary>
    /// Number assigned by the simulator.
    /// </summary>
    public int Value { get; }
}
