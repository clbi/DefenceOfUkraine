using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>Turns events from the simulation into text, stings and announcer voices.</summary>
internal sealed class Alerts
{
    /// <summary>Alerts of the same kind closer than this are shown once.</summary>
    private const int RepeatTicks = 15 * WorldMath.TicksPerSecond;

    private readonly Hud _hud;
    private readonly Dictionary<string, int> _lastShown = [];
    private readonly HashSet<int> _ownBuildings = [];
    private bool _lowPower;
    private bool _radar;
    private bool _started;

    public Alerts(Hud hud)
    {
        _hud = hud;
        Feed = new MessageFeed(6, 7, alignRight: true);
    }

    public MessageFeed Feed { get; }

    /// <summary>Where the last alert with a place happened, in world pixels.</summary>
    public Vector2? LastPlace { get; private set; }

    /// <summary>Call after every step.</summary>
    public void Update()
    {
        foreach (SimEvent simEvent in _hud.Sim.Events)
        {
            Handle(simEvent);
        }
        WatchPowerAndRadar();
        _ownBuildings.Clear();
        foreach (Building building in _hud.World.Buildings)
        {
            if (building.Owner == _hud.Session.LocalSeat)
            {
                _ownBuildings.Add(building.Id);
            }
        }
    }

    public void ShowBeacon(Beacon beacon)
    {
        Player sender = _hud.World.Players[beacon.Seat];
        LastPlace = Hud.ToPixels(beacon.X, beacon.Y);
        Feed.Add(Loc.T("hud.alert.beacon", _hud.NameOf(sender)), HudStyle.Text, HudStyle.Icon("ping"), sender.Color);
    }

    private void Handle(SimEvent e)
    {
        int me = _hud.Session.LocalSeat;
        bool mine = me >= 0 && e.Seat == me && !_hud.IsSpectator;
        bool ally = me >= 0 && e.Seat >= 0 && !mine && _hud.World.AreAllies(me, e.Seat);
        GameData data = _hud.Sim.Data;
        switch (e.Type)
        {
            case SimEventType.BaseUnderAttack when mine:
                Show("base_under_attack", HudStyle.Danger, "under_attack", "alert_attack", "voice_base_under_attack", e);
                break;
            case SimEventType.HarvesterUnderAttack when mine:
                Show("harvester_under_attack", HudStyle.Danger, "under_attack", "alert_attack", "voice_harvester_under_attack", e);
                break;
            case SimEventType.BaseUnderAttack or SimEventType.HarvesterUnderAttack when ally:
                Show("ally_under_attack", HudStyle.Warning, "under_attack", "alert_attack", "voice_ally_under_attack", e, NameOf(e.Seat));
                break;
            case SimEventType.StorageFull when mine:
                Show("storage_full", HudStyle.Warning, "storage", "alert_info", "voice_storage_full", e);
                break;
            case SimEventType.InsufficientCredits when mine:
                Show("insufficient_credits", HudStyle.Warning, "credits", "alert_info", "voice_insufficient_credits", e);
                break;
            case SimEventType.NoExit when mine:
                Show("no_exit", HudStyle.Warning, "warning", "alert_info", null, e);
                break;

            case SimEventType.UnitReady when mine:
                Sound("unit_ready", "voice_unit_ready");
                break;
            case SimEventType.BuildingReady when mine:
                Show("building_ready", HudStyle.Good, "ready", "build_complete", "voice_construction_complete", e,
                    HudStyle.BuildingName(data.Buildings[e.TypeIndex].Id));
                _hud.OpenBuildMenuFor(data.Buildings[e.TypeIndex]);
                break;
            case SimEventType.DeliveryArrived when mine:
                Show("delivery", HudStyle.Good, "ready", "alert_info", "voice_spaceport_delivery", e);
                break;
            case SimEventType.ReinforcementsAnnounced when mine:
                ShowReinforcements("reinforcements_coming", HudStyle.Text, null, null, e);
                break;
            case SimEventType.ReinforcementsArrived when mine:
                ShowReinforcements("reinforcements_here", HudStyle.Good, "alert_info", "voice_reinforcements_arrived", e);
                break;
            case SimEventType.PalaceReady when mine:
                Show("palace_ready", HudStyle.Good, "ready", "alert_info", "voice_palace_ready", e);
                break;
            case SimEventType.BuildingCaptured when mine:
                Show("building_captured", HudStyle.Good, "capture", null, "voice_building_captured", e);
                break;
            case SimEventType.BuildingCaptured when _ownBuildings.Contains(e.EntityId):
                Show("building_taken", HudStyle.Danger, "capture", "alert_attack", "voice_building_lost", e,
                    HudStyle.BuildingName(data.Buildings[e.TypeIndex].Id));
                break;
            case SimEventType.BuildingSold when mine:
                Sound(null, "voice_building_sold");
                break;
            case SimEventType.BuildingDestroyed when mine:
                Show("building_lost", HudStyle.Danger, "warning", null, "voice_building_lost", e,
                    HudStyle.BuildingName(data.Buildings[e.TypeIndex].Id));
                break;
            case SimEventType.UnitDestroyed when mine && data.Units[e.TypeIndex].IsHarvester:
                Show("harvester_lost", HudStyle.Danger, "warning", null, "voice_harvester_lost", e);
                break;
            case SimEventType.UnitDestroyed when mine:
                Sound(null, "voice_unit_lost");
                break;
            case SimEventType.CommandRejected when mine:
                Sound("ui_error", null);
                break;

            case SimEventType.MissileLaunched:
                Show("missile", HudStyle.Danger, "warning", null, "voice_hammerfall_launched", e with { X = 0, Y = 0 });
                break;
            case SimEventType.BeastSighted when mine || (e.Seat < 0 && Sees(e)):
                Show("beast_sighted", HudStyle.Warning, "warning", "alert_sand_beast", "voice_sand_beast_detected", e);
                break;
            case SimEventType.BeastSurfacing when mine || (e.Seat < 0 && Sees(e)):
                Show("beast_surfacing", HudStyle.Danger, "warning", "alert_sand_beast", "voice_sand_beast_attack", e);
                break;
            case SimEventType.BeastAte when mine:
                Show("beast_ate", HudStyle.Danger, "warning", null, null, e, HudStyle.UnitName(data.Units[e.TypeIndex].Id));
                break;

            case SimEventType.PlayerEliminated:
                Player loser = _hud.World.Players[e.Seat];
                Feed.Add(Loc.T(e.Seat == me ? "hud.alert.you_eliminated" : "hud.alert.eliminated", _hud.NameOf(loser)),
                    HudStyle.Text, HudStyle.Icon("eliminated"), loser.Color);
                if (!_hud.World.Finished && e.Seat != me)
                {
                    Sound("alert_info", "voice_player_defeated");
                }
                break;
            case SimEventType.PlayerTakenOver:
                Player taken = _hud.World.Players[e.Seat];
                Feed.Add(Loc.T("hud.alert.taken_over", _hud.NameOf(taken)), HudStyle.Text, HudStyle.Icon("computer"), taken.Color);
                Sound("ui_player_left", "voice_computer_takeover");
                break;
            case SimEventType.Paused:
                Sound(null, "voice_game_paused");
                break;
            case SimEventType.Resumed:
                Sound(null, "voice_game_resumed");
                break;
        }
    }

    private void ShowReinforcements(string id, Color color, string? sound, string? voice, SimEvent e)
    {
        ReinforcementPackage package = _hud.World.Players[e.Seat].Faction.Reinforcements!.Packages[e.TypeIndex];
        Show($"{id}.{package.From.ToString().ToLowerInvariant()}", color, "ready", sound, voice, e, HudStyle.Contents(package));
    }

    private void WatchPowerAndRadar()
    {
        if (!_hud.CanCommand)
        {
            return;
        }
        Player player = _hud.World.Players[_hud.Session.LocalSeat];
        bool radar = _hud.RadarOnline;
        if (_started && player.LowPower != _lowPower)
        {
            if (player.LowPower)
            {
                Show("low_power", HudStyle.Danger, "power_low", "alert_low_power", "voice_low_power", default);
            }
            else
            {
                Show("power_restored", HudStyle.Good, "power", "power_up", "voice_power_restored", default);
            }
        }
        if (_started && radar != _radar)
        {
            Sound(radar ? "radar_online" : "radar_offline", radar ? "voice_radar_online" : "voice_radar_offline");
        }
        (_lowPower, _radar, _started) = (player.LowPower, radar, true);
    }

    private void Show(string id, Color color, string icon, string? sound, string? voice, SimEvent e, params object[] args)
    {
        if (e.X != 0 || e.Y != 0)
        {
            LastPlace = Hud.ToPixels(e.X, e.Y);
        }
        string text = Loc.T($"hud.alert.{id}", args);
        int now = _hud.World.Tick;
        if (_lastShown.TryGetValue(text, out int last) && now - last < RepeatTicks)
        {
            return;
        }
        _lastShown[text] = now;
        Feed.Add(text, color, HudStyle.Icon(icon));
        Sound(sound, voice);
    }

    private void Sound(string? sound, string? voice)
    {
        if (sound is not null)
        {
            _hud.Match.Play(sound);
        }
        if (voice is not null)
        {
            _hud.Match.Play(voice);
        }
    }

    private string NameOf(int seat) => _hud.NameOf(_hud.World.Players[seat]);

    private bool Sees(SimEvent e) =>
        _hud.Seat < 0 || _hud.Sim.View(_hud.Seat).IsVisible(_hud.World.CellAtWorld(e.X, e.Y));
}
