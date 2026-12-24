namespace Models;

/// <summary>
/// A goal in the private scoring scenario for one match.
/// </summary>
/// <param name="Minute">
/// Elapsed match time when the goal is scored.
/// </param>
/// <param name="Home">
/// Whether the home team scores.
/// </param>
public readonly record struct Goal(
    TimeSpan Minute,
    bool Home);
