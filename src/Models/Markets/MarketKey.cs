namespace Models;

/// <summary>
/// Isolates one market of one fixture.
/// </summary>
/// <param name="Fixture">
/// The shared match identifier.
/// </param>
/// <param name="Market">
/// Market and goal line.
/// </param>
public readonly record struct MarketKey(
    FixtureId Fixture,
    Market Market)
{
    /// <summary>
    /// Number of prices required before a market is eligible.
    /// </summary>
    public int Size => Market == Market.Winner ? WINNER_COUNT : TOTAL_COUNT;

    private const int WINNER_COUNT = 3;
    private const int TOTAL_COUNT = 2;
}
