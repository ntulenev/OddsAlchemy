using Abstractions.Application;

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
            BoardDto.FromDomain(board.Read(history: true)));
        _ = api.MapPut("/rules", ApplyRule);
        _ = api.MapPost("/rules/preview", Preview);
        _ = api.MapPut("/feeds", ConfigureFeed);
        _ = api.MapPut("/profiles/reset", ResetProviders);
    }

    private static BoardDto ResetProviders(IProviderService providers,
        IBoardReader board)
    {
        providers.ResetProfiles();
        return BoardDto.FromDomain(board.Read(history: false));
    }

    private static IResult Preview(RecipeDto rule, IRuleService rules) =>
        rule.ToDomain() is { } policy && rules.Preview(policy) is { } markets
            ? TypedResults.Ok(markets.Select(m => new ComparisonDto(
                LineDto.FromDomain(m.Draft), m.Published)).ToArray())
            : InvalidRule();

    private static IResult InvalidRule() =>
        Results.Problem("Check the market, strategy, age, quality and feed weights.",
            statusCode: StatusCodes.Status400BadRequest);

    private static IResult ApplyRule(RecipeDto rule, IRuleService rules,
        IBoardReader board)
    {
        if (rule.ToDomain() is not { } policy || !rules.TryApply(policy))
        {
            return InvalidRule();
        }
        return TypedResults.Ok(BoardDto.FromDomain(board.Read(history: false)));
    }

    private static IResult ConfigureFeed(FeedDto source,
        IProviderService providers, IBoardReader board)
    {
        if (!providers.TryConfigure(new(new(source.Id), source.Name, source.LatencyMs,
            source.IntervalMs, source.Quality, source.Partial, source.Paused,
            source.PreMatchIntervalSeconds)))
        {
            return Results.Problem("Unknown feed or unsupported simulation settings.",
                statusCode: StatusCodes.Status400BadRequest);
        }
        return TypedResults.Ok(BoardDto.FromDomain(board.Read(history: false)));
    }
}
