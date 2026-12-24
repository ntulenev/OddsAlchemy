using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Maintains a bounded, continuous schedule with three-hour extensions.
/// </summary>
public sealed class MatchSchedule
{
    /// <summary>
    /// Schedules the opening six hours and assigns a unique identity per slot.
    /// </summary>
    /// <param name="start">
    /// First kickoff at host startup.
    /// </param>
    /// <param name="random">
    /// Random source for reproducible scoring scenarios.
    /// </param>
    public MatchSchedule(DateTimeOffset start, Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        _random = random;
        _origin = start;
        _nextAppend = start + _extension;
        AppendUntil(start + _extension + _extension);
        _window = Snapshot();
    }

    /// <summary>
    /// Advances through kickoffs and extension boundaries, including after sleep.
    /// </summary>
    /// <param name="now">
    /// Time of the current delivery tick.
    /// </param>
    public MatchWindow Advance(DateTimeOffset now)
    {
        if (now < _window.Fixtures[0].End)
        {
            return _window;
        }

        while (now >= _nextAppend)
        {
            _nextAppend += _extension;
            AppendUntil(_nextAppend + _extension);
            RetireCompleted(now);
        }
        RetireCompleted(now);
        _window = Snapshot();
        return _window;
    }

    /// <summary>
    /// Competitions available to the policy editor, including future fixtures.
    /// </summary>
    public static ImmutableArray<string> Leagues => [.. _pairings.Select(p => p.League)];

    private void RetireCompleted(DateTimeOffset now)
    {
        while (_upcoming.TryPeek(out var match) && match.End <= now)
        {
            _previous = _upcoming.Dequeue();
        }
    }

    private MatchWindow Snapshot() =>
        new([.. _upcoming.Take(VISIBLE)], _previous, _nextAppend, _until);

    private void AppendUntil(DateTimeOffset horizon)
    {
        while (_origin + Fixture.Duration * _created < horizon)
        {
            var pair = _pairings[_created % _pairings.Length];
            var kickoff = _origin + Fixture.Duration * _created;
            _created++;
            var fixture = new Fixture(new(_created), pair.Home, pair.Away,
                pair.League, pair.Win, pair.Draw, kickoff, GenerateGoals(pair.Win));
            _upcoming.Enqueue(fixture);
            _until = fixture.End;
        }
    }

    private ImmutableArray<Goal> GenerateGoals(double homeChance)
    {
        // Illustrative low-score weights, independent of the pricing calculation.
        int home = GoalCount(homeChance - BALANCED_CHANCE);
        int away = GoalCount(BALANCED_CHANCE - homeChance);
        int end = (int)Fixture.Duration.TotalSeconds;
        var times = new HashSet<int>();
        while (times.Count < home + away)
        {
            _ = times.Add(_random.Next(1, end));
        }
        return [.. times.Select((seconds, i) =>
            new Goal(TimeSpan.FromSeconds(seconds), i < home)).OrderBy(g => g.Minute)];
    }

    private int GoalCount(double advantage)
    {
        double draw = _random.NextDouble() + advantage * STRENGTH;
        return draw switch
        {
            < NO_GOALS => 0,
            < ONE_GOAL => 1,
            < TWO_GOALS => 2,
            _ => Score.MAX_PER_TEAM
        };
    }

    private const int VISIBLE = 3;
    private const double BALANCED_CHANCE = .36;
    private const double STRENGTH = .55;
    private const double NO_GOALS = .26;
    private const double ONE_GOAL = .65;
    private const double TWO_GOALS = .90;
    private static readonly TimeSpan _extension = TimeSpan.FromHours(3);
    private static readonly (string Home, string Away, string League,
        double Win, double Draw)[] _pairings =
    [
        ("Northbridge FC", "Kingsport United", "Premier League", .46, .285),
        ("Real Montaña", "Valencia Norte", "La Liga", .38, .305),
        ("Milano Verde", "Torino City", "Serie A", .51, .255),
        ("FC Rhein", "Berlin 04", "Bundesliga", .415, .275),
        ("Olympique Sud", "Paris Étoile", "Ligue 1", .32, .285)
    ];
    private readonly Queue<Fixture> _upcoming = [];
    private readonly DateTimeOffset _origin;
    private readonly Random _random;
    private DateTimeOffset _nextAppend;
    private DateTimeOffset _until;
    private MatchWindow _window;
    private Fixture? _previous;
    private int _created;
}
