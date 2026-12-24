using System.Collections.Immutable;

namespace Models.Tests;

public sealed class PricingBoundaryTests
{
    [Fact]
    public void OnlyTheConfiguredProvidersCanPriceTheExpectedMarket()
    {
        var book = new MarketBook();
        var rule = PricingRule.Create(Market.Winner, _feeds);
        var recipe = Recipe.CreateDefault(Market.Winner, _feeds);
        var match = new MatchSchedule(_now, new Random(41)).Advance(_now).Fixtures[0];

        Assert.True(recipe.Supports([_feeds[1], _feeds[0]]));
        Assert.False(recipe.Supports(default));
        Assert.False(recipe.Supports([_feeds[0], _feeds[1], _feeds[0]]));
        Assert.False(recipe.Supports([_feeds[0], _feeds[0]]));
        Assert.Throws<ArgumentException>(() =>
            recipe.Explain(match, book, [_feeds[0]], _now));
        Assert.Throws<ArgumentException>(() =>
            book.Evaluate(new(new(1), Market.Total25), rule, _feeds, _now));
        Assert.Throws<ArgumentException>(() =>
            book.Evaluate(_key, rule with { MinSources = 0 }, _feeds, _now));
        Assert.Throws<ArgumentException>(() =>
            book.Evaluate(_key, rule, [_feeds[0]], _now));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void InvalidFirstSequenceCannotSeedAnOutcome(long sequence)
    {
        var book = new MarketBook();
        var quote = new Quote(new(1), _key, 0, 2m, _now, _now, sequence, false);

        Assert.False(book.Accept(quote));
        Assert.True(book.Accept(quote with { Sequence = 1 }));
    }

    [Fact]
    public void FutureDeliveriesStayIneligibleUntilArrival()
    {
        var book = new MarketBook();
        var rule = PricingRule.Create(Market.Winner, _feeds);
        var arrival = _now.AddMilliseconds(10);
        for (int i = 0; i < _key.Size; i++)
        {
            Assert.True(book.Accept(new(new(1), _key, i, 3, _now, arrival, 1, false)));
        }

        Assert.Empty(book.Evaluate(_key, rule, _feeds, _now).Prices);
        Assert.Equal<decimal>([3, 3, 3], book.Evaluate(_key, rule, _feeds,
            arrival).Prices);
    }

    [Fact]
    public void MarginOnOneProviderNormalizesPricesAndHonorsThePriceFloor()
    {
        var book = new MarketBook();
        var key = new MarketKey(new(1), Market.Total25);
        var rule = PricingRule.Create(Market.Total25, _feeds) with
        {
            Strategy = Strategy.Priority,
            MarginPercent = 20,
            MaxDeviation = 1
        };
        Assert.True(book.Accept(new(new(1), key, 0, 1.01m, _now, _now, 1, false)));
        Assert.True(book.Accept(new(new(1), key, 1, 10m, _now, _now, 1, false)));

        var result = book.Evaluate(key, rule, _feeds, _now);

        Assert.Equal<decimal>([1.01m, 9.08m], result.Prices);
        Assert.NotNull(result.Calculation);
        Assert.True(result.Calculation.BeforeRounding[0] < 1);
        Assert.Null(result.Inputs[0].Deviation);
        Assert.Equal("Incomplete", result.Inputs[1].Exclusion);
    }

    private static readonly DateTimeOffset _now = DateTimeOffset.UnixEpoch;
    private static readonly MarketKey _key = new(new(1), Market.Winner);
    private static readonly ImmutableArray<FeedProfile> _feeds =
        [FeedProfile.Create(new(1)), FeedProfile.Create(new(2))];
}
