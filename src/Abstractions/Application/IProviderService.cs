using Models;

namespace Abstractions.Application;

/// <summary>
/// Controls simulated provider delivery and outages.
/// </summary>
public interface IProviderService
{
    /// <summary>
    /// Changes an existing provider profile and reevaluates affected markets.
    /// </summary>
    /// <param name="profile">
    /// New delivery settings for the identified source.
    /// </param>
    bool TryConfigure(FeedProfile profile);

    /// <summary>
    /// Restores every simulated provider without changing market rules.
    /// </summary>
    void ResetProfiles();
}
