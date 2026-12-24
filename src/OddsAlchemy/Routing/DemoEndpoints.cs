using Abstractions.Application;

using OddsAlchemy.Hosting;
using OddsAlchemy.Realtime;

using Transport;

namespace OddsAlchemy.Routing;

/// <summary>
/// Maps read and mutation operations for the local demo.
/// </summary>
internal static class DemoEndpoints
{
    /// <summary>
    /// Registers snapshot, simulator, policy and live streaming endpoints.
    /// </summary>
    /// <param name="app">
    /// Configured ASP.NET Core host.
    /// </param>
    public static void MapDemo(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        _ = app.MapHub<BoardHub>("/live");
        _ = app.MapGet("/health", () => TypedResults.Ok());
        var api = app.MapGroup("/api");
        _ = api.MapGet("/board", (IBoardReader board) =>
            BoardResponse.Create(board.Read(history: true)));
        _ = api.MapPut("/rules", ApplyRule);
        _ = api.MapPost("/rules/preview", Preview);
        _ = api.MapPut("/feeds", ConfigureFeed);
        _ = api.MapPut("/profiles/reset", (IProviderService providers) =>
            BoardResponse.Create(providers.ResetProfiles()));
    }

    private static IResult Preview(RecipeDto rule, IRuleService rules) =>
        rule.ToDomain() is { } policy && rules.Preview(policy) is { } markets
            ? TypedResults.Ok(markets.Select(ComparisonDto.FromDomain).ToArray())
            : InvalidRule();

    private static IResult InvalidRule() =>
        Results.Problem("Check the market, strategy, age, quality and feed weights.",
            statusCode: StatusCodes.Status400BadRequest);

    private static IResult ApplyRule(RecipeDto rule, IRuleService rules) =>
        rule.ToDomain() is { } recipe && rules.Apply(recipe) is { } state
            ? TypedResults.Ok(BoardResponse.Create(state))
            : InvalidRule();

    private static IResult ConfigureFeed(FeedDto source, IProviderService providers) =>
        source.ToDomain() is { } feed && providers.Configure(feed) is { } state
            ? TypedResults.Ok(BoardResponse.Create(state))
            : Results.Problem("Unknown feed or unsupported simulation settings.",
                statusCode: StatusCodes.Status400BadRequest);
}
