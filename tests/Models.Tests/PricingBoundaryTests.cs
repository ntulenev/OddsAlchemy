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

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(101)]
    public void ConsensusPreservesExcludedProvidersAndNeverDividesByBadOdds(int odds)
    {
        var feeds = new ProviderRoster(4).Profiles;
        var rule = PricingRule.Create(Market.Winner, feeds) with
        {
            Strategy = Strategy.Blend,
            MaxDeviation = 5,
            MinSources = 3
        };
        var book = new MarketBook();
        foreach (var feed in feeds)
        {
            for (int i = 0; i < _key.Size; i++)
            {
                decimal price = feed == feeds[0] && i == 0 ? odds : 3m;
                Assert.True(book.Accept(new(feed.Id, _key, i, price, _now, _now,
                    1, false)));
            }
        }

        var line = book.Evaluate(_key, rule, feeds, _now);

        Assert.Equal("Outlier", line.Inputs[0].Exclusion);
        Assert.Null(line.Inputs[0].Deviation);
        Assert.All(line.Inputs.Skip(1), input => Assert.Equal(0m, input.Deviation));
        Assert.Equal<FeedId>([new(2), new(3), new(4)], line.Selected);
        Assert.Equal<decimal>([3, 3, 3], line.Prices);
    }

    [Theory]
    [InlineData(Market.Winner)]
    [InlineData(Market.Total25)]
    public void FullTimeClosesEvenFreshLinesInTheRuleAndExplanation(Market market)
    {
        var fixture = new Fixture(new(1), "Home", "Away", "La Liga", .4, .3, _now, []);
        var key = new MarketKey(fixture.Id, market);
        var recipe = Recipe.CreateDefault(market, _feeds);
        var last = fixture.End.AddTicks(-1);
        var book = new MarketBook();
        for (int i = 0; i < key.Size; i++)
        {
            var quote = new Quote(new(1), key, i, key.Size, last, last, 1, false);
            Assert.True(book.Accept(quote));
        }

        Assert.NotEmpty(recipe.Evaluate(fixture, book, _feeds, last).Prices);
        Assert.Empty(recipe.Evaluate(fixture, book, _feeds, fixture.End).Prices);
        var result = recipe.Explain(fixture, book, _feeds, fixture.End)[^1].Result;
        Assert.NotNull(result);
        Assert.Empty(result.Prices);
        Assert.Equal("Match finished.", result.Reason);
        Assert.All(result.Inputs, input => Assert.Equal("Decided", input.Exclusion));
    }

    private static readonly DateTimeOffset _now = DateTimeOffset.UnixEpoch;
    private static readonly MarketKey _key = new(new(1), Market.Winner);
    private static readonly ImmutableArray<FeedProfile> _feeds =
        [FeedProfile.Create(new(1)), FeedProfile.Create(new(2))];
}
