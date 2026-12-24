namespace Models;

/// <summary>
/// Score relationships available to the visual rule builder.
/// </summary>
public enum ScoreFilter
{
    /// <summary>
    /// All scorelines.
    /// </summary>
    Any,

    /// <summary>
    /// The teams have scored equally.
    /// </summary>
    Tied,

    /// <summary>
    /// Home team is ahead.
    /// </summary>
    HomeLeads,

    /// <summary>
    /// Away team is ahead.
    /// </summary>
    AwayLeads
}
