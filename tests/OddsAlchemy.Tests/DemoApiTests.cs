using System.Net;
using System.Net.Http.Json;
using System.Reflection;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

using Transport;

namespace OddsAlchemy.Tests;

public sealed class DemoApiTests
{
    [Fact]
    public async Task BoardIdentifiesTheRunningReleaseAsync()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        var board = await WaitForSimulationAsync(client);
        var version = typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>();

        Assert.NotNull(version);
        Assert.Equal(version.InformationalVersion.Split('+')[0], board.Version);
        Assert.Matches(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$", board.Version);
    }

    [Theory]
    [InlineData("odds.example.test:5076")]
    [InlineData("192.0.2.10:5076")]
    public async Task AcceptsNonLocalHostHeadersAsync(string hostHeader)
    {
        await using var host = new WebApplicationFactory<Program>();
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Host = hostHeader;

        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OutageSwitchesFeedsAndInvalidChangesDoNotMutateRulesAsync()
    {
        await using var host = new WebApplicationFactory<Program>();
        using var client = host.CreateClient();
        var state = await WaitForSimulationAsync(client);
        Assert.Equal(3, state.Feeds.Length);
        Assert.Contains(state.Markets,
            m => m.Market == "Total25" && m.Prices.Length == 2);
        var rule = state.Policies[0];
        using var preview = await client.PostAsJsonAsync("/api/rules/preview",
            rule with { Rules = [rule.Rules[0] with { MinQuality = 100 }] });
        preview.EnsureSuccessStatusCode();
        var proposed = await preview.Content.ReadFromJsonAsync<ComparisonDto[]>();
        Assert.NotNull(proposed);
        Assert.Equal(state.Fixtures.Length, proposed.Length);
        Assert.All(proposed, line =>
        {
            Assert.Empty(line.Draft.Prices);
            Assert.NotEmpty(line.Published);
            Assert.Equal<decimal>(line.Published, line.Active.Prices);
            Assert.Equal(proposed[0].At, line.At);
            Assert.Equal(line.Fixture.Id, line.Draft.Fixture);
            Assert.Equal(100, Assert.Single(line.DraftTrace.Steps).Rule.MinQuality);
            Assert.Equal(0, Assert.Single(line.ActiveTrace.Steps).Rule.MinQuality);
            Assert.Equal(line.Feeds.Length, line.Draft.Inputs.Length);
        });
        using var bad = await client.PutAsJsonAsync("/api/rules",
            rule with { Rules = [rule.Rules[0] with { Strategy = "1" }] });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        using var invalid = await client.PutAsJsonAsync("/api/feeds",
            state.Feeds[0] with { Quality = -1 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var changed = await client.PutAsJsonAsync("/api/feeds",
            state.Feeds[0] with { Paused = true });
        changed.EnsureSuccessStatusCode();
        var after = await changed.Content.ReadFromJsonAsync<BoardDto>();
        Assert.NotNull(after);
        Assert.Equal("Priority", after.Policies[0].Rules[0].Strategy);
        Assert.Equal(2, Assert.Single(after.Markets[0].Selected));
        Assert.Equal("Paused", after.Markets[0].Inputs[0].Exclusion);
    }

    [Fact]
    public async Task PreMatchIntervalIsValidatedAndResetsPerSessionAsync()
    {
        await using var host = new WebApplicationFactory<Program>();
        using var client = host.CreateClient();
        var initial = await WaitForSimulationAsync(client);
        Assert.All(initial.Feeds, f => Assert.Equal(30, f.PreMatchIntervalSeconds));
        var atlas = initial.Feeds[0] with { PreMatchIntervalSeconds = 60 };
        using var changed = await client.PutAsJsonAsync("/api/feeds", atlas);
        changed.EnsureSuccessStatusCode();
        foreach (int seconds in new[] { 0, 601 })
        {
            using var invalid = await client.PutAsJsonAsync("/api/feeds",
                atlas with { PreMatchIntervalSeconds = seconds });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        }
        var board = await WaitForSimulationAsync(client);
        Assert.Equal(atlas, board.Feeds[0]);
        Assert.Equal(initial.Feeds[1], board.Feeds[1]);
        using var reset = await client.PutAsJsonAsync("/api/profiles/reset", new { });
        reset.EnsureSuccessStatusCode();
        var restored = await WaitForSimulationAsync(client);
        Assert.Equal<FeedDto>(initial.Feeds, restored.Feeds);
    }

    [Fact]
    public async Task InvalidConditionsCannotChangeThePublishedRuleAsync()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        var board = await WaitForSimulationAsync(client);
        var recipe = board.Policies[0];
        var fallback = Assert.Single(recipe.Rules);
        var step = fallback with
        {
            When = new(true, null, 0, 90, 0, "HomeLeads"),
            Strategy = "Freshest"
        };
        var proposed = recipe with { Rules = [step, fallback] };
        using var applied = await client.PutAsJsonAsync("/api/rules", proposed);
        applied.EnsureSuccessStatusCode();

        var invalid = step with { When = new(false, null, 0, 90, 1, "Tied") };
        var rejected = recipe with { Rules = [invalid, fallback] };
        using var preview = await client.PostAsJsonAsync("/api/rules/preview", rejected);
        using var update = await client.PutAsJsonAsync("/api/rules", rejected);

        Assert.Equal(HttpStatusCode.BadRequest, preview.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
        var saved = (await WaitForSimulationAsync(client)).Policies[0].Rules;
        Assert.Equal(2, saved.Length);
        Assert.Equal(step.When, saved[0].When);
        Assert.Equal(step.Strategy, saved[0].Strategy);
        Assert.Null(saved[1].When);
    }

    [Fact]
    public async Task ConfigurableFeedCountIsValidatedOnStartAsync()
    {
        await using var app = new WebApplicationFactory<Program>();
        await using var small = app.WithWebHostBuilder(b =>
            b.UseSetting("Simulation:FeedCount", "1"));
        using var client = small.CreateClient();
        Assert.Single((await WaitForSimulationAsync(client)).Feeds);
        await using var invalid = app.WithWebHostBuilder(b =>
            b.UseSetting("Simulation:FeedCount", "0"));
        Assert.Throws<OptionsValidationException>(() => invalid.CreateClient());
    }

    private static async Task<BoardDto> WaitForSimulationAsync(HttpClient client)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            var state = await client.GetFromJsonAsync<BoardDto>("/api/board",
                limit.Token);
            if (state is not null && state.Markets.Length > 0
                && state.Markets.All(m => m.Selected.Length > 0))
            {
                return state;
            }
            await Task.Delay(50, limit.Token);
        }
    }
}
