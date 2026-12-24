using Logic.Simulation;

using Microsoft.Extensions.Options;

using Models;

namespace Logic.Tests;

public sealed class PublicationTests
{
    [Fact]
    public void SameSeedReplaysPricesAndDeliveryTimes()
    {
        var first = new MatchSimulation(_start, new Random(17));
        var replay = new MatchSimulation(_start, new Random(17));
        var feed = FeedProfile.Create(new(1));
        for (var now = _start; now <= _start.AddSeconds(5); now += first.Tick)
        {
            var expected = first.Advance(now, [feed]);
            var actual = replay.Advance(now, [feed]);
            Assert.Equal<Quote>(expected.Updates, actual.Updates);
        }
    }

    [Fact]
    public void UnsupportedProviderCannotAdvanceTheSchedule()
    {
        var sim = new MatchSimulation(_start, new Random(17));
        var last = FeedProfile.Create(new(SimulationOptions.MAX_FEEDS));
        var invalid = FeedProfile.Create(new(SimulationOptions.MAX_FEEDS + 1));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            sim.Advance(_start.AddHours(6), [last, invalid]));

        var frame = sim.Advance(_start, [last]);
        Assert.Equal(_start, frame.Window.Fixtures[0].Kickoff);
        Assert.NotEmpty(frame.Updates);
        Assert.All(frame.Updates, q => Assert.Equal(last.Id, q.Feed));
    }

    [Fact]
    public void PausingOneProviderKeepsOtherPricesAndDeliveriesReproducible()
    {
        var baseline = new MatchSimulation(_start, new Random(17));
        var outage = new MatchSimulation(_start, new Random(17));
        var atlas = FeedProfile.Create(new(1));
        var beacon = FeedProfile.Create(new(2));
        var paused = atlas with { Paused = true };
        for (var now = _start; now <= _start.AddSeconds(5); now += baseline.Tick)
        {
            var expected = baseline.Advance(now, [atlas, beacon]);
            var actual = outage.Advance(now, [paused, beacon]);
            Assert.Equal(OrderedQuotes(expected, beacon.Id),
                OrderedQuotes(actual, beacon.Id));
        }
    }

    private static IEnumerable<Quote> OrderedQuotes(Frame frame, FeedId feed) =>
        frame.Updates.Where(q => q.Feed == feed)
            .OrderBy(q => q.Sequence).ThenBy(q => q.Key.Market)
            .ThenBy(q => q.Outcome);

    [Fact]
    public void LiveAndUpcomingMatchesFollowIndependentProviderIntervals()
    {
        var sim = new MatchSimulation(_start, new Random(17));
        var atlas = FeedProfile.Create(new(1)).WithSettings(0, 750, 30, 98,
            partial: false, paused: false)!;
        var beacon = FeedProfile.Create(new(2)).WithSettings(0, 1000, 10, 94,
            partial: false, paused: false)!;
        Frame Advance(DateTimeOffset now)
        {
            return sim.Advance(now, [atlas, beacon]);
        }

        var initial = Advance(_start);
        var live = initial.Window.Fixtures[0].Id;
        Assert.Equal(30, initial.Updates.Length);
        var fast = Advance(_start.AddMilliseconds(750));
        Assert.Equal(5, fast.Updates.Length);
        Assert.All(fast.Updates, q =>
        {
            Assert.Equal(live, q.Key.Fixture);
            Assert.Equal(atlas.Id, q.Feed);
        });

        var first = Advance(_start.AddSeconds(10));
        var early = first.Updates.Where(q => q.Key.Fixture != live).ToArray();
        Assert.Equal(10, early.Length);
        Assert.All(early, q => Assert.Equal(beacon.Id, q.Feed));
        var before = Advance(_start.AddSeconds(30).AddTicks(-1));
        Assert.DoesNotContain(before.Updates,
            q => q.Feed == atlas.Id && q.Key.Fixture != live);
        var next = Advance(_start.AddSeconds(30));
        Assert.Equal(10, next.Updates.Length);
        Assert.All(next.Updates, q => Assert.Equal(atlas.Id, q.Feed));

        atlas = atlas.WithSettings(0, 750, 2, 98, false, false)!;
        var changed = Advance(_start.AddSeconds(32));
        Assert.Equal(10, changed.Updates.Count(q => q.Key.Fixture != live));
        Assert.Contains(changed.Updates, q => q.Key.Fixture == live);
    }

    [Fact]
    public void GoalsLeaveUpcomingPublicationsAndPendingDeliveriesAlone()
    {
        var sim = new MatchSimulation(_start, new Random(17));
        var feed = FeedProfile.Create(new(1)).WithSettings(500, 750, 30, 98,
            partial: false, paused: false)!;
        var initial = sim.Advance(_start, [feed]);
        var match = initial.Window.Fixtures[0];
        var goal = _start + match.Goals[0].Minute;
        var sent = goal.AddMilliseconds(-100);
        _ = sim.Advance(sent, [feed]);
        var scored = sim.Advance(goal, [feed]);
        Assert.Equal(5, scored.Updates.Length);
        Assert.All(scored.Updates, q => Assert.Equal(match.Id, q.Key.Fixture));
        var delivered = sim.Advance(goal.AddMilliseconds(600), [feed]);
        Assert.Equal(10, delivered.Updates.Length);
        Assert.All(delivered.Updates, q =>
        {
            Assert.NotEqual(match.Id, q.Key.Fixture);
            Assert.Equal(sent, q.SourceTime);
        });
    }

    [Fact]
    public void PartialRotationsKeepBothUpcomingMarketsEligibleBetweenUpdates()
    {
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var sim = new MatchSimulation(_start, new Random(17));
        var until = _start.AddSeconds(95);
        for (var now = _start; now <= until; now += sim.Tick)
        {
            engine.Process(sim.Advance(now, engine.Feeds));
            var state = engine.Read(false);
            var live = state.Window.Fixtures[0].Id;
            foreach (var line in state.Markets.Where(m => m.Key.Fixture != live))
            {
                Assert.NotEmpty(line.Prices);
                Assert.All(line.Inputs, input => Assert.Null(input.Exclusion));
                Assert.Equal(32500, line.Inputs[0].MaxAgeMs);
                Assert.Equal(line.Key.Size * 30000 + 2500, line.Inputs[2].MaxAgeMs);
                if (now == until)
                {
                    Assert.All(line.Inputs[2].Quotes,
                        q => Assert.True(q.SourceTime > _start));
                }
            }
        }
    }

    [Fact]
    public void PreMatchAgeCanBeTightenedWithoutChangingLiveExpiry()
    {
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var sim = new MatchSimulation(_start, new Random(17));
        engine.Process(sim.Advance(_start, engine.Feeds));
        engine.Process(sim.Advance(_start.AddSeconds(1), engine.Feeds));
        var state = engine.Read(false);
        var rule = state.Policies[0].Rules[0] with { PreMatchMaxAgeMs = 500 };
        var draft = engine.Preview(Recipe.TryCreate(Market.Winner, [rule])!)!.Value;
        Assert.NotEmpty(draft[0].Draft.Prices);
        Assert.All(draft.Skip(1), line =>
        {
            Assert.NotEmpty(line.Published);
            Assert.Empty(line.Draft.Prices);
            Assert.All(line.Draft.Inputs, i => Assert.Equal("Stale", i.Exclusion));
        });
    }

    private static readonly DateTimeOffset _start = DateTimeOffset.UnixEpoch;
}
