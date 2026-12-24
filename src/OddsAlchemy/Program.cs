using OddsAlchemy.Hosting;
using OddsAlchemy.Routing;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});
builder.Services.AddProblemDetails();
builder.Services.AddDemo(builder.Configuration);

var app = builder.Build();
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapDemo();
await app.RunAsync();

/// <summary>
/// Entry point for integration tests against the real HTTP pipeline.
/// </summary>
public partial class Program;
