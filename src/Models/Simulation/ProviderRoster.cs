using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Maintains the fixed membership and editable profiles of one simulation.
/// </summary>
public sealed class ProviderRoster
{
    /// <summary>
    /// Creates the configured providers in identifier order.
    /// </summary>
    /// <param name="count">
    /// Number of providers in this session.
    /// </param>
    public ProviderRoster(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count,
            SimulationOptions.MAX_FEEDS);
        _defaults = [.. Enumerable.Range(1, count)
            .Select(i => FeedProfile.Create(new(i)))];
        Profiles = _defaults;
    }

    /// <summary>
    /// Snapshot of the profiles as of the most recent change.
    /// </summary>
    public ImmutableArray<FeedProfile> Profiles { get; private set; }

    /// <summary>
    /// Checks membership before accepting updates or settings.
    /// </summary>
    /// <param name="id">
    /// Provider identity supplied by the caller.
    /// </param>
    public bool Contains(FeedId id) => id.Value > 0 && id.Value <= Profiles.Length;

    /// <summary>
    /// Only active members may deliver updates to the board.
    /// </summary>
    /// <param name="id">
    /// Provider that produced an incoming quote.
    /// </param>
    public bool CanPublish(FeedId id) => Contains(id) && !Profiles[id.Value - 1].Paused;

    /// <summary>
    /// Replaces the settings of an existing provider without adding a provider.
    /// </summary>
    /// <param name="profile">
    /// Validated provider settings.
    /// </param>
    public bool TryConfigure(FeedProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (!Contains(profile.Id))
        {
            return false;
        }
        Profiles = Profiles.SetItem(profile.Id.Value - 1, profile);
        return true;
    }

    /// <summary>
    /// Restores every provider to its original settings.
    /// </summary>
    public void Reset() => Profiles = _defaults;

    private readonly ImmutableArray<FeedProfile> _defaults;
}
