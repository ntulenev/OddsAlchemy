using Models;

namespace Logic.Simulation;

/// <summary>
/// Generates correlated, evolving prices from one timeline shared by every feed.
/// </summary>
internal static class MatchScenario
{
    /// <summary>
    /// Derives all outcomes from the same fixture probabilities before feed noise.
    /// </summary>
    /// <param name="fixture">
    /// Fixture with baseline probabilities.
    /// </param>
    /// <param name="market">
    /// Market and line being simulated.
    /// </param>
    /// <param name="time">
    /// Source publication time.
    /// </param>
    /// <param name="quality">
    /// Source score controlling its independent pricing error.
    /// </param>
    /// <param name="random">
    /// Provider random source for repeatable price variation.
    /// </param>
    internal static decimal[] Prices(Fixture fixture, Market market,
        DateTimeOffset time, int quality, Random random)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(random);
        var elapsed = time - fixture.Kickoff;
        var score = fixture.ScoreAt(time);
        if (market == Market.Total25 && score.TotalDecided)
        {
            return [];
        }
        bool live = elapsed >= TimeSpan.Zero;
        double progress = Math.Clamp(elapsed / Fixture.Duration, 0, 1);
        double seconds = elapsed.TotalSeconds * (live ? 1 : PRE_MATCH_SPEED)
            + fixture.Id.Value * FIXTURE_PHASE;
        double pressure = Wave(seconds);
        double draw = fixture.DrawChance + DRAW_SWING * Wave(seconds + DRAW_PHASE);
        double home = fixture.HomeChance + HOME_SWING * pressure;
        double over = BASE_TOTAL + TOTAL_SWING * Wave(seconds + TOTAL_PHASE);
        double[] probabilities;
        if (market == Market.Winner)
        {
            int margin = score.Home - score.Away;
            double lead = 1 - Math.Pow(LEAD_DISCOUNT, Math.Abs(margin));
            double certainty = lead + (1 - lead) * progress * progress;
            probabilities = [home, draw, 1 - home - draw];
            int leader = margin switch { > 0 => 0, 0 => 1, _ => 2 };
            for (int i = 0; i < probabilities.Length; i++)
            {
                probabilities[i] *= 1 - certainty;
            }
            probabilities[leader] += certainty;
        }
        else
        {
            over = (over + (score.Home + score.Away) * GOAL_LIFT) * (1 - progress);
            probabilities = [over, 1 - over];
        }
        double noise = (FeedProfile.MAX_QUALITY - quality) * NOISE_PER_POINT;
        return [.. probabilities.Select(p => Price(p, noise, random))];
    }

    private static decimal Price(double probability, double noise, Random random)
    {
        double uncertainty = (random.NextDouble() - MIDPOINT) * noise;
        double raw = 1 / (Math.Max(PROBABILITY_FLOOR, probability) * MARGIN);
        return decimal.Round((decimal)Math.Max(MIN_PRICE, raw + uncertainty),
            DECIMAL_PLACES);
    }

    private static double Wave(double seconds) =>
        SLOW_WEIGHT * Math.Sin(seconds / SLOW_PERIOD)
        + MEDIUM_WEIGHT * Math.Sin(seconds / MEDIUM_PERIOD)
        + FAST_WEIGHT * Math.Sin(seconds / FAST_PERIOD)
        + TICK_WEIGHT * Math.Cos(seconds * TICK_RATE);

    private const double PROBABILITY_FLOOR = .012;
    private const double MIN_PRICE = 1.01;
    private const double PRE_MATCH_SPEED = .16;
    private const double GOAL_LIFT = .18;
    private const double LEAD_DISCOUNT = .56;
    private const double FIXTURE_PHASE = 73;
    private const double DRAW_PHASE = 37;
    private const double TOTAL_PHASE = 19;
    private const double HOME_SWING = .054;
    private const double DRAW_SWING = .026;
    private const double TOTAL_SWING = .065;
    private const double BASE_TOTAL = .52;
    private const double SLOW_WEIGHT = .55;
    private const double MEDIUM_WEIGHT = .30;
    private const double FAST_WEIGHT = .15;
    private const double TICK_WEIGHT = .09;
    private const double SLOW_PERIOD = 12.7;
    private const double MEDIUM_PERIOD = 4.3;
    private const double FAST_PERIOD = 1.53;
    private const double TICK_RATE = 2.8;
    private const double MARGIN = 1.04;
    private const double MIDPOINT = .5;
    private const double NOISE_PER_POINT = .006;
    private const int DECIMAL_PLACES = 2;
}
