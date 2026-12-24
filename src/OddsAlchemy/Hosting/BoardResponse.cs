using System.Reflection;

using Models;

using Transport;

namespace OddsAlchemy.Hosting;

/// <summary>
/// Adds the running host release to HTTP and SignalR board snapshots.
/// </summary>
internal static class BoardResponse
{
    /// <summary>
    /// Combines the session snapshot with the release of the process serving it.
    /// </summary>
    /// <param name="state">
    /// Snapshot from the in-memory session.
    /// </param>
    internal static BoardDto Create(DemoSnapshot state) =>
        BoardDto.FromDomain(state, _version);

    private const char BUILD_METADATA_SEPARATOR = '+';
    private static readonly string _version = typeof(Program).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
        .InformationalVersion.Split(BUILD_METADATA_SEPARATOR)[0];
}
