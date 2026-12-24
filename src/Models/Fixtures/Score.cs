namespace Models;

/// <summary>
/// Score known to viewers at a specific instant.
/// </summary>
/// <param name="Home">
/// Home goals already scored.
/// </param>
/// <param name="Away">
/// Away goals already scored.
/// </param>
public readonly record struct Score(
    int Home,
    int Away)
{
    /// <summary>
    /// Indicates that the over or under outcome can no longer change.
    /// </summary>
    public bool TotalDecided => Home + Away >= WINNING_TOTAL;

    /// <summary>
    /// Highest score generated for either team in one demo match.
    /// </summary>
    internal const int MAX_PER_TEAM = 3;

    /// <summary>
    /// Highest attainable combined score across both teams.
    /// </summary>
    internal const int MAX_TOTAL = 2 * MAX_PER_TEAM;

    private const int WINNING_TOTAL = 3;
}
