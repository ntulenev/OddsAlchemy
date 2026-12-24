namespace Models;

/// <summary>
/// Defines a market and its exact line and outcome order.
/// </summary>
public enum Market
{
    /// <summary>
    /// Home win, draw and away win at full time.
    /// </summary>
    Winner,

    /// <summary>
    /// Over and under exactly 2.5 goals.
    /// </summary>
    Total25
}
