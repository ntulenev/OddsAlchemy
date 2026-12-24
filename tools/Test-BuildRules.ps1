param([string]$MSBuild)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $PSScriptRoot).Path
$name = 'RuleProbe' + [guid]::NewGuid().ToString('N')
$directory = (New-Item -ItemType Directory -Path (Join-Path $root $name)).FullName
$project = Join-Path $directory 'Probe.csproj'
$source = Join-Path $directory 'Probe.cs'

function Invoke-ProbeBuild([bool]$TestProject, [string[]]$Expected) {
    $arguments = @($project, '-restore', '-t:Build', '-nologo', '-v:q', "-p:IsTestProject=$TestProject")
    if ($MSBuild) { $lines = & $MSBuild @arguments 2>&1 }
    else { $lines = & dotnet msbuild @arguments 2>&1 }
    $failed = $LASTEXITCODE -ne 0
    $log = $lines -join [Environment]::NewLine
    if ($failed -ne ($Expected.Count -gt 0)) { throw "Unexpected build result. $log" }
    foreach ($pattern in $Expected) {
        if ($log -notmatch $pattern) { throw "Expected $pattern. $log" }
    }
    Write-Output "Verified IsTestProject=$TestProject with $($Expected.Count) expected checks."
}

try {
    Set-Content -LiteralPath $project -Value @"
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <ProjectReference Include="../../src/Abstractions/Abstractions.csproj" />
    <ProjectReference Include="../../src/Transport/Transport.csproj" />
  </ItemGroup>
</Project>
"@
    Set-Content -LiteralPath $source -Value @"
internal sealed class Sample
{
    internal Sample() { }
    public int Value => 1;
    public void Execute() { }
}
"@
    Invoke-ProbeBuild $false @('1,1\): error OA001','3,5\): error OA001','4,5\): error OA001','5,5\): error OA001')
    Invoke-ProbeBuild $true @()

    Set-Content -LiteralPath $source -Value @"
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>Single line</summary>
internal sealed class Sample
{
    private const int COUNT = 42;
    /// <summary>
    /// Checks the input.
    /// </summary>
    /// <param name="value"> </param>
    /// <returns>Invalid format</returns>
    public int Execute(int value, ILogger? logger = null) => value + 42;
    public int Missing(int value) => value;
    private static ILogger GetLogger() => NullLogger.Instance;
    private static string? Read(IConfiguration configuration) => configuration["Test"];
    private static void Configure(WebApplication app)
    {
        _ = app.MapGet("/forbidden", (Abstractions.IFrameChannel stream) => stream.ToString());
    }
    private sealed class Nested;
}
"@
    Invoke-ProbeBuild $false @('OA001','OA002','OA003','OA004','OA005','OA006','OA007','OA008','OA009')
    Set-Content -LiteralPath $source -Value 'internal interface IFirst { } internal interface ISecond { }'
    Invoke-ProbeBuild $true @('OA004')

    Set-Content -LiteralPath $source -Value @"
using Abstractions.Application;

using Microsoft.AspNetCore.Builder;

using Transport;

/// <summary>
/// Valid route bindings for the application and its request types.
/// </summary>
internal static class AllowedRoutes
{
    private static int Draft(RecipeDto recipe, IRuleService service) => 1;

    private static void Configure(WebApplication app)
    {
        _ = app.MapPost("/draft", Draft);
        _ = app.MapPost("/recipe", (RecipeDto recipe, IRuleService rules) => 1);
        _ = app.MapGet("/read", (IBoardReader board, CancellationToken token) => 1);
    }
}
"@
    Invoke-ProbeBuild $false @()

    Set-Content -LiteralPath $source -Value @"
using Abstractions;

using Microsoft.AspNetCore.Builder;

/// <summary>
/// Worker dependencies must be rejected for each form of endpoint registration.
/// </summary>
internal static class InvalidRoutes
{
    private static int Worker(IFrameWriter writer) => 0;

    private static void Configure(WebApplication app)
    {
        Func<IFrameWriter, int> variable = Worker;
        _ = app.MapGet("/method", Worker);
        _ = app.MapGet("/delegate", variable);
        _ = app.MapGet("/lambda", (IFrameReader reader) => 1);
        _ = app.MapGet("/nested", (IEnumerable<IFrameReader> readers) => 1);
        _ = app.MapGet("/service", (IDisposable service) => 1);
    }
}
"@
    Invoke-ProbeBuild $false @('15,.*error OA009','16,.*error OA009','17,.*error OA009',
        '18,.*error OA009','19,.*error OA009')

    $project = Join-Path $directory 'Logic.csproj'
    Set-Content -LiteralPath $project -Value @"
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <ProjectReference Include="../../src/Transport/Transport.csproj" />
  </ItemGroup>
</Project>
"@
    Invoke-ProbeBuild $false @('OA010: Logic cannot reference Transport')
}
finally {
    if ((Resolve-Path -LiteralPath $directory).Path -eq (Join-Path $root $name) -and $name -match '^RuleProbe[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $directory -Recurse -Force
    }
}

exit 0
