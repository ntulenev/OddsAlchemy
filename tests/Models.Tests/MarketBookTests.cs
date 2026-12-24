using System.Collections.Immutable;

namespace Models.Tests;

public sealed class MarketBookTests
{
    [Fact]
    public void PartialUpdatesCannotReplaceOtherOutcomesOrRegressTime()
    {
        var book = new MarketBook();
        var key = new MarketKey(new(1), Market.Winner);
        var feeds = new ProviderRoster(1).Profiles;
        var policy = PricingRule.Create(Market.Winner, feeds);
        var first = new Quote(new(1), key, 0, 2m, _start, _start, 1, false);
        Assert.True(book.Accept(first));
        Assert.False(book.Accept(first with { Odds = 3m }));
        Assert.False(book.Accept(first with
        {
            Sequence = 2,
            SourceTime = _start.AddSeconds(-1)
        }));
        Assert.False(book.Accept(first with { Sequence = 0 }));
        Assert.False(book.Accept(first with { Outcome = 3 }));
        Assert.True(book.Accept(first with { Key = new(new(2), Market.Winner) }));
        Assert.True(book.Accept(first with { Key = new(new(1), Market.Total25) }));
        Assert.True(book.Accept(first with { Outcome = 1, Odds = 4m }));
        var partial = book.Evaluate(key, policy, feeds, _start);
        Assert.Empty(partial.Prices);
        Assert.Equal("Incomplete", partial.Inputs[0].Exclusion);

        Assert.True(book.Accept(first with { Outcome = 2, Odds = 4m }));
        Assert.Equal<decimal>([2m, 4m, 4m],
            book.Evaluate(key, policy, feeds, _start).Prices);
        Assert.True(book.Accept(first with
        {
            Sequence = 2,
            Suspended = true
        }));
        Assert.Empty(book.Evaluate(key, policy, feeds, _start).Prices);
    }

    [Fact]
    public void OverridesAndProbabilityDeviationFilterWholeProviderLines()
    {
        ImmutableArray<FeedProfile> feeds =
            [FeedProfile.Create(new(1)), FeedProfile.Create(new(2)),
            FeedProfile.Create(new(3))];
        var key = new MarketKey(new(1), Market.Winner);
        var rule = PricingRule.Create(Market.Winner, feeds);
        var book = new MarketBook();
        decimal[][] prices = [[4, 2, 4], [2, 4, 4], [2, 3.8m, 3.8m]];
        foreach (var feed in feeds)
        {
            for (int outcome = 0; outcome < key.Size; outcome++)
            {
                Assert.True(book.Accept(new(feed.Id, key, outcome,
                    prices[feed.Id.Value - 1][outcome], _start,
                    _start.AddMilliseconds(300), 1, false)));
            }
        }
        var now = _start.AddMilliseconds(500);
        var state = book.Evaluate(key, rule with { MaxDeviation = 5 }, feeds, now);
        Assert.Equal("Deviation", state.Inputs[0].Exclusion);
        Assert.Equal(new FeedId(2), Assert.Single(state.Selected));
        var overrides = rule with
        {
            Sources = [new(new(1), 1, 250), new(new(2), 1), new(new(3), 1, null, 1)]
        };
        var limited = book.Evaluate(key, overrides, feeds, now);
        Assert.Equal("Stale", limited.Inputs[0].Exclusion);
        Assert.Equal("Overround", limited.Inputs[2].Exclusion);
        Assert.Empty(book.Evaluate(key, rule with { MaxLatencyMs = 200 },
            feeds, now).Prices);
    }

    private static readonly DateTimeOffset _start = DateTimeOffset.UnixEpoch;
}
