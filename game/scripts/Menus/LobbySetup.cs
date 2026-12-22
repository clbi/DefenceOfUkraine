using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Menus;

/// <summary>Shows a network lobby as a match that is being set up.</summary>
public sealed class LobbySetup(Lobby lobby, GameContent content) : IMatchSetup
{
    private static readonly SeatKind[] AllKinds =
        [SeatKind.Open, SeatKind.Closed, SeatKind.AiEasy, SeatKind.AiNormal, SeatKind.AiHard];
    private readonly HostLobby? _host = lobby as HostLobby;

    public event Action? Changed
    {
        add => lobby.Changed += value;
        remove => lobby.Changed -= value;
    }

    /// <summary>The host tried to choose a map that does not suit everyone in the lobby.</summary>
    public event Action? MapRefused;

    public MatchSettings Settings => lobby.State.Settings;
    public MapData Map => content.Map(Settings.MapId);
    public int LocalSeat => lobby.LocalSeat;
    public bool CanEditMatch => _host is not null;

    public bool CanEditSeat(int seat) => seat == LocalSeat || (_host is not null && KindOf(seat) >= SeatKind.AiEasy);

    public SeatKind? KindOf(int seat) => Settings.Seats[seat].Controller switch
    {
        Controller.Human => null,
        Controller.AiEasy => SeatKind.AiEasy,
        Controller.AiNormal => SeatKind.AiNormal,
        Controller.AiHard => SeatKind.AiHard,
        _ => lobby.State.Seats[seat].Open ? SeatKind.Open : SeatKind.Closed,
    };

    public IReadOnlyList<SeatKind> KindChoices(int seat) => _host is null || KindOf(seat) is null ? [] : AllKinds;

    public bool CanKick(int seat) => _host is not null && seat != LocalSeat && KindOf(seat) is null;
    public void Kick(int seat) => _host?.Kick(seat);

    public void SetKind(int seat, SeatKind kind)
    {
        bool isNewComputer = kind >= SeatKind.AiEasy && KindOf(seat) < SeatKind.AiEasy;
        if (_host?.SetSeat(seat, kind) == true && isNewComputer && !content.Data.Rules.Teams.ByFaction)
        {
            // Variety from the start, instead of the same faction in every seat.
            _host.SetAiFaction(seat, seat % content.Data.Factions.Count);
        }
    }


    public void SetFaction(int seat, int faction) => Set(seat, faction, lobby.SetFaction, _host is null ? null : _host.SetAiFaction);
    public void SetColor(int seat, int color) => Set(seat, color, lobby.SetColor, _host is null ? null : _host.SetAiColor);
    public void SetTeam(int seat, int team) => Set(seat, team, lobby.SetTeam, _host is null ? null : _host.SetAiTeam);
    public void SetStart(int seat, int start) => Set(seat, start, lobby.SetStartPosition, _host is null ? null : _host.SetAiStartPosition);

    public void SetMap(string mapId)
    {
        if (_host?.SetMap(mapId) == false)
        {
            MapRefused?.Invoke();
        }
    }

    public void SetCredits(int credits) => _host?.SetCredits(credits);
    public void SetSpeed(int percent) => _host?.SetSpeed(percent);
    public void SetSandBeast(bool enabled) => _host?.SetSandBeast(enabled);

    private void Set(int seat, int value, Action<int> setOwn, Action<int, int>? setAi)
    {
        if (seat == LocalSeat)
        {
            setOwn(value);
        }
        else
        {
            setAi?.Invoke(seat, value);
        }
    }
}
