using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Menus;

/// <summary>
/// The match that is being set up, as <see cref="MatchSetupView"/> shows it. A skirmish and a
/// network lobby both implement this. A change may be refused, or take a moment to arrive from
/// the host, so the view only shows what <see cref="Settings"/> says after <see cref="Changed"/>.
/// </summary>
public interface IMatchSetup
{
    event Action? Changed;

    MatchSettings Settings { get; }
    MapData Map { get; }
    int LocalSeat { get; }

    /// <summary>True when the local player may change the map and the match options.</summary>
    bool CanEditMatch { get; }

    /// <summary>True when the local player may change faction, color, team and start of a seat.</summary>
    bool CanEditSeat(int seat);

    /// <summary>What the seat holds, or null when a human has it.</summary>
    SeatKind? KindOf(int seat);

    /// <summary>What the local player may put in a seat. Empty when they have no say.</summary>
    IReadOnlyList<SeatKind> KindChoices(int seat);

    bool CanKick(int seat);
    void Kick(int seat);
    void SetKind(int seat, SeatKind kind);
    void SetFaction(int seat, int faction);
    void SetColor(int seat, int color);
    void SetTeam(int seat, int team);
    void SetStart(int seat, int start);

    void SetMap(string mapId);
    void SetCredits(int credits);
    void SetSpeed(int percent);
    void SetSandBeast(bool enabled);
}
