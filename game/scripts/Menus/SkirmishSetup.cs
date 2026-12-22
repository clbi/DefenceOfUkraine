using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Menus;

/// <summary>A match on this computer against computer opponents. The player always has seat 0.</summary>
public sealed class SkirmishSetup : IMatchSetup
{
    private static readonly SeatKind[] OpponentKinds = [SeatKind.Closed, SeatKind.AiEasy, SeatKind.AiNormal, SeatKind.AiHard];
    private readonly GameContent _content;

    public SkirmishSetup(GameContent content, string playerName)
    {
        _content = content;
        Map = content.Maps.FirstOrDefault(map => map.MaxPlayers == MatchSettings.SeatCount) ?? content.Maps[0];
        Settings = new MatchSettings { MapId = Map.Id, StartingCredits = content.Data.Rules.Economy.DefaultStartingCredits };
        for (int i = 0; i < MatchSettings.SeatCount; i++)
        {
            SeatSettings seat = Settings.Seats[i];
            seat.Faction = i % content.Data.Factions.Count;
            seat.Team = i;
            seat.Color = i;
            seat.StartPosition = i;
        }
        Settings.Seats[0].Controller = Controller.Human;
        Settings.Seats[0].Name = playerName;
        Settings.Seats[1].Controller = Controller.AiNormal;
        Sides.Arrange(Settings, Map, content.Data);
    }

    public event Action? Changed;

    public MatchSettings Settings { get; }
    public MapData Map { get; private set; }
    public int LocalSeat => 0;
    public bool CanEditMatch => true;

    /// <summary>True when at least two teams take part, and none is too large.</summary>
    public bool CanStart => !Sides.IsAnyTooLarge(Settings, _content.Data.Rules.Teams) && Settings.Seats.Where(seat => seat.Controller != Controller.Empty)
        .Select(seat => seat.Team).Distinct().Count() > 1;

    public bool CanEditSeat(int seat) => Settings.Seats[seat].Controller != Controller.Empty;

    public SeatKind? KindOf(int seat) => Settings.Seats[seat].Controller switch
    {
        Controller.Human => null,
        Controller.AiEasy => SeatKind.AiEasy,
        Controller.AiNormal => SeatKind.AiNormal,
        Controller.AiHard => SeatKind.AiHard,
        _ => SeatKind.Closed,
    };

    public IReadOnlyList<SeatKind> KindChoices(int seat) => seat == LocalSeat ? [] : OpponentKinds;

    public bool CanKick(int seat) => false;
    public void Kick(int seat) { }

    public void SetKind(int seat, SeatKind kind) => Change(() =>
    {
        SeatSettings settings = Settings.Seats[seat];
        bool isNew = settings.Controller == Controller.Empty;
        settings.Controller = kind switch
        {
            SeatKind.AiEasy => Controller.AiEasy,
            SeatKind.AiNormal => Controller.AiNormal,
            SeatKind.AiHard => Controller.AiHard,
            _ => Controller.Empty,
        };
        if (isNew)
        {
            Sides.Join(Settings, seat, _content.Data);
        }
    });

    public void SetFaction(int seat, int faction) => Change(() => Settings.Seats[seat].Faction = faction);
    public void SetTeam(int seat, int team) => Change(() => Settings.Seats[seat].Team = team);

    /// <summary>Colors and start positions are unique, so the seat that had it gets the old one.</summary>
    public void SetColor(int seat, int color) => Change(() =>
    {
        foreach (SeatSettings other in Settings.Seats.Where(other => other.Color == color))
        {
            other.Color = Settings.Seats[seat].Color;
        }
        Settings.Seats[seat].Color = color;
    });

    public void SetStart(int seat, int start) => Change(() =>
    {
        foreach (SeatSettings other in Settings.Seats.Where(other => other.StartPosition == start))
        {
            other.StartPosition = Settings.Seats[seat].StartPosition;
        }
        Settings.Seats[seat].StartPosition = start;
    });

    public void SetMap(string mapId) => Change(() =>
    {
        Map = _content.Map(mapId);
        Settings.MapId = mapId;
        for (int i = 0; i < MatchSettings.SeatCount; i++)
        {
            Settings.Seats[i].StartPosition = i;
            if (i >= Map.MaxPlayers)
            {
                Settings.Seats[i].Controller = Controller.Empty;
            }
        }
    });

    public void SetCredits(int credits) => Change(() => Settings.StartingCredits = credits);
    public void SetSpeed(int percent) => Change(() => Settings.GameSpeedPercent = percent);
    public void SetSandBeast(bool enabled) => Change(() => Settings.SandBeastEnabled = enabled);

    /// <summary>Settings for the match, with a new seed and names for the computer opponents.</summary>
    public MatchSettings Finish()
    {
        MatchSettings settings = MatchSettings.FromBytes(Settings.ToBytes());
        settings.Seed = (ulong)Random.Shared.NextInt64();
        for (int i = 0; i < MatchSettings.SeatCount; i++)
        {
            SeatSettings seat = settings.Seats[i];
            if (seat.Controller is Controller.AiEasy or Controller.AiNormal or Controller.AiHard)
            {
                seat.Name = Loc.T("menu.setup.computer_name", i + 1);
            }
        }
        return settings;
    }

    private void Change(Action change)
    {
        change();
        Sides.Arrange(Settings, Map, _content.Data);
        Changed?.Invoke();
    }
}
