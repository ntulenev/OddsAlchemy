namespace Models;

/// <summary>
/// Selects the pricing algorithm for an eligible set of sources.
/// </summary>
public enum Strategy
{
    /// <summary>
    /// Use the highest ranked eligible provider.
    /// </summary>
    Priority,

    /// <summary>
    /// Choose the most recently completed set of outcomes.
    /// </summary>
    Freshest,

    /// <summary>
    /// Combine normalized implied probabilities across eligible feeds.
    /// </summary>
    Blend
}
