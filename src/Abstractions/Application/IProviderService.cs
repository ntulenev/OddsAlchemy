using Models;

namespace Abstractions.Application;

/// <summary>
/// Controls simulated provider delivery and outages.
/// </summary>
public interface IProviderService
{
    /// <summary>
    /// Returns the repriced board, or null for an unknown provider.
    /// </summary>
    /// <param name="profile">
    /// New delivery settings for the identified source.
    /// </param>
    DemoSnapshot? Configure(FeedProfile profile);

    /// <summary>
    /// Restores every simulated provider without changing market rules.
    /// </summary>
    DemoSnapshot ResetProfiles();
}
