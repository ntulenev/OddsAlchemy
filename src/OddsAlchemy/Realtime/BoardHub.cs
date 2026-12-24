using Microsoft.AspNetCore.SignalR;

namespace OddsAlchemy.Realtime;

/// <summary>
/// Push-only hub for all viewers of the current simulation.
/// </summary>
internal sealed class BoardHub : Hub;
