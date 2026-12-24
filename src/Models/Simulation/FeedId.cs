namespace Models;

/// <summary>
/// Identifies a provider within the current session.
/// </summary>
/// <param name="Value">
/// One-based number assigned to the source.
/// </param>
public readonly record struct FeedId(
    int Value);
