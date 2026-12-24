using System.Collections.Immutable;

namespace Models.Tests;

public sealed class MarketBookTests
{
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
