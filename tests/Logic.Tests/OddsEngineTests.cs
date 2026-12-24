using System.Collections.Immutable;

using Microsoft.Extensions.Options;

using Models;

namespace Logic.Tests;

public sealed class OddsEngineTests
{
    [Fact]
    public void PartialUpdatesCannotReplaceOtherOutcomesOrRegressTime()
    {
        var book = new MarketBook();
        var first = Quote(1, 0, 2m);
        Assert.True(book.Accept(first));
        Assert.False(book.Accept(first with { Odds = 3m }));
        Assert.False(book.Accept(first with
        {
            Sequence = 2,
            SourceTime = _now.AddSeconds(-1)
        }));
        Assert.False(book.Accept(first with { Sequence = 0 }));
        Assert.False(book.Accept(first with { Outcome = 3 }));
        Assert.True(book.Accept(first with { Key = new(new(2), Market.Winner) }));
        Assert.True(book.Accept(first with { Key = new(new(1), Market.Total25) }));
        Assert.True(book.Accept(Quote(1, 1, 4m)));
        var partial = book.Evaluate(_key, _policy, _feeds, _now);
        Assert.Empty(partial.Prices);
        Assert.Equal("Incomplete", partial.Inputs[0].Exclusion);

        Assert.True(book.Accept(Quote(1, 2, 4m)));
        Assert.Equal<decimal>([2m, 4m, 4m],
            book.Evaluate(_key, _policy, _feeds, _now).Prices);
        Assert.True(book.Accept(first with
        {
            Sequence = 2,
            Suspended = true
        }));
        Assert.Empty(book.Evaluate(_key, _policy, _feeds, _now).Prices);
    }

    [Fact]
    public void OldestOutcomeControlsExpiryAndFallbackEvenWithoutArrivals()
    {
        var engine = CreateEngine();
        engine.Process(new(_now, _window, [.. Line(1), .. Line(2)]));
        var original = engine.Read(true);
        var later = _now.AddSeconds(2);
        engine.Process(new(later, _window, [.. Line(2, 2, later),
            Quote(1, 0, 2.5m) with
            { Sequence = 2, SourceTime = later, ReceivedAt = later }]));
        Assert.Equal(new FeedId(1),
            Assert.Single(engine.Read(true).Markets[0].Selected));
        engine.Process(new(_now.AddSeconds(3), _window, []));
        var next = engine.Read(true);
        Assert.Equal("Stale", next.Markets[0].Inputs[0].Exclusion);
        Assert.Equal(new FeedId(2), Assert.Single(next.Markets[0].Selected));
        Assert.Equal(new FeedId(1), Assert.Single(original.Markets[0].Selected));
        Assert.Equal(2m, original.Markets[0].Prices[0]);
        Assert.Contains("Fallback", next.Markets[0].Reason);
        engine.Process(new(_now.AddSeconds(5), _window, []));
        Assert.Empty(engine.Read(true).Markets[0].Prices);
        var size = engine.Read(true).Changes.Length;
        engine.Process(new(_now.AddSeconds(6), _window, []));
        Assert.Equal(size, engine.Read(true).Changes.Length);
        engine.Process(new(_now.AddMinutes(4), _window, []));
        Assert.Empty(engine.Read(true).Changes);
    }

    [Fact]
    public void FreshestRequiresCompleteEligibleInputsAndIgnoresDeliveryOrder()
    {
        var engine = CreateEngine();
        var now = _now.AddSeconds(1);
        engine.Process(new(now, _window, [.. Line(2, 1, now), .. Line(1)
            .Select(q => q with { ReceivedAt = now })]));
        Assert.True(Apply(engine, _policy with { Strategy = Strategy.Freshest }));
        Assert.Equal(new FeedId(2), Assert.Single(
            engine.Read(false).Markets[0].Selected));
        Assert.True(Apply(engine,
            _policy with { Strategy = Strategy.Freshest, MinQuality = 96 }));
        Assert.Equal(new FeedId(1), Assert.Single(
            engine.Read(false).Markets[0].Selected));
        Assert.NotNull(engine.Configure(_feeds[0] with { Paused = true }));
        Assert.Empty(engine.Read(false).Markets[0].Prices);
        engine.ResetProfiles();
        Assert.Equal(new FeedId(1), Assert.Single(
            engine.Read(false).Markets[0].Selected));
    }

    [Fact]
    public void BlendRemovesEachMarginAndRenormalizesAfterExclusion()
    {
        var engine = CreateEngine();
        engine.Process(new(_now, _window, [.. Line(1), Quote(2, 0, 3.2m),
            Quote(2, 1, 1.6m), Quote(2, 2, 3.2m)]));
        Assert.True(Apply(engine, _policy with
        {
            Strategy = Strategy.Blend,
            Sources = [new(new(1), 3), new(new(2), 1), new(new(3), 0)]
        }));
        var line = engine.Read(true).Markets[0];
        Assert.Equal<decimal>([2.29m, 3.2m, 4m], line.Prices);
        Assert.Equal<FeedId>([new FeedId(1), new FeedId(2)], line.Selected);
        Assert.NotNull(engine.Configure(_feeds[0] with { Paused = true }));
        Assert.Equal<decimal>([4m, 2m, 4m], engine.Read(true).Markets[0].Prices);
    }

    [Fact]
    public void ExplanationUsesTheSameNormalizedBlendAndMarginAsPublishedOdds()
    {
        var engine = CreateEngine();
        engine.Process(new(_now, _window, [.. Line(1), Quote(2, 0, 3.2m),
            Quote(2, 1, 1.6m), Quote(2, 2, 3.2m)]));
        var rule = _policy with
        {
            Strategy = Strategy.Blend,
            MarginPercent = 4,
            Sources = [new(new(1), 3), new(new(2), 1), new(new(3), 0)]
        };
        var recipe = Recipe.TryCreate(Market.Winner, [rule]);
        Assert.NotNull(recipe);
        var preview = engine.Preview(recipe)!.Value[0];
        var math = preview.Draft.Calculation;
        Assert.NotNull(math);
        Assert.Equal<decimal>([16m / 7, 3.2m, 4m], math.FairPrices);
        Assert.Equal(4m / 1.04m, math.BeforeRounding[2]);
        Assert.Equal<decimal>([2.20m, 3.08m, 3.85m], math.Prices);
        Assert.Equal<decimal>([2m, 4m, 4m], preview.Published);
        Assert.Null(preview.Active.Calculation);

        var changed = engine.Apply(recipe);
        Assert.NotNull(changed);
        var after = engine.Preview(recipe)!.Value[0];
        Assert.Equal<decimal>(math.Prices, changed.Markets[0].Prices);
        Assert.Equal<decimal>(math.Prices, after.Published);
        Assert.Equal<decimal>(math.Prices, after.ActiveSteps[^1].Result!.Prices);
        Assert.Equal<decimal>([2m, 4m, 4m], preview.Published);
    }

    [Fact]
    public void InvalidSettingsAndIncoherentPricesNeverReachOutput()
    {
        var engine = CreateEngine();
        var snapshot = engine.Read(false);
        Assert.False(Apply(engine, _policy with { MaxAgeMs = -1 }));
        Assert.False(Apply(engine, _policy with { Sources = [] }));
        Assert.False(Apply(engine, _policy with
        {
            Sources = [.. _policy.Sources.Select(s => s with { Weight = 0 })]
        }));
        Assert.False(Apply(engine, _policy with
        {
            Sources = [new(new(1), 1), new(new(1), 1), new(new(3), 1)]
        }));
        Assert.Null(engine.Configure(FeedProfile.Create(new(4))));
        Assert.Equal(snapshot.Revision, engine.Read(false).Revision);
        engine.Process(new(_now, _window,
            [.. Line(1).Select(q => q with { Odds = 1.02m })]));
        var line = engine.Read(false).Markets[0];
        Assert.Equal("Outlier", line.Inputs[0].Exclusion);
        Assert.Empty(line.Prices);
    }

    [Fact]
    public void UnrelatedAndFutureQuotesCannotPolluteTheBookOrJournal()
    {
        var engine = CreateEngine();
        var now = _now.AddSeconds(1);
        var quote = Quote(1, 0, 2m);
        engine.Process(new(now, _window, [
            quote with { Feed = new(7) },
            quote with { Key = new(new(9), Market.Winner) },
            quote with { Key = new(new(1), (Market)99) },
            quote with { ReceivedAt = now.AddSeconds(1) },
            .. Line(1, 1, now)]));
        var result = engine.Read(true);
        Assert.Equal(3, result.Recent.Length);
        Assert.Equal<decimal>([2, 4, 4], result.Markets[0].Prices);
        engine.Process(new(_now, _window, [.. Line(2)]));
        Assert.Equal(result.Revision, engine.Read(true).Revision);
        Assert.Equal(now, engine.Read(true).Time);
    }

    [Fact]
    public void DraftAndApplyRequireTheSessionRosterAndReturnStableSnapshots()
    {
        var engine = CreateEngine();
        var subset = Recipe.CreateDefault(Market.Winner, [_feeds[0]]);
        var original = engine.Read(false);
        Assert.Null(engine.Preview(subset));
        Assert.Null(engine.Apply(subset));
        Assert.Equal(original.Revision, engine.Read(false).Revision);
        var paused = engine.Configure(_feeds[0] with { Paused = true });
        Assert.NotNull(paused);
        var reset = engine.ResetProfiles();
        Assert.True(paused.Feeds[0].Paused);
        Assert.False(reset.Feeds[0].Paused);
        Assert.Equal(paused.Revision + 1, reset.Revision);
    }

    private static bool Apply(OddsEngine engine, PricingRule policy) =>
        Recipe.TryCreate(policy.Market, [policy]) is { } recipe
        && engine.Apply(recipe) is not null;

    private static OddsEngine CreateEngine()
    {
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        engine.Process(new(_now, _window, []));
        return engine;
    }

    private static Quote Quote(int feed, int index, decimal odds) =>
        new(new(feed), _key, index, odds, _now, _now, 1, false);

    private static IEnumerable<Quote> Line(int feed, int sequence = 1,
        DateTimeOffset? at = null) =>
        new[] { Quote(feed, 0, 2m), Quote(feed, 1, 4m), Quote(feed, 2, 4m) }
            .Select(q => q with
            {
                SourceTime = at ?? _now,
                ReceivedAt = at ?? _now,
                Sequence = sequence
            });

    private static readonly DateTimeOffset _now = DateTimeOffset.UnixEpoch.AddDays(1);
    private static readonly MatchWindow _window =
        new MatchSchedule(_now, new Random(42)).Advance(_now);
    private static readonly MarketKey _key = new(new(1), Market.Winner);
    private static readonly ImmutableArray<FeedProfile> _feeds =
        [FeedProfile.Create(new(1)), FeedProfile.Create(new(2)),
            FeedProfile.Create(new(3))];
    private static readonly PricingRule _policy =
        PricingRule.Create(Market.Winner, _feeds);
}
