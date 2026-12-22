using Godot;
using Sandbreaker.Game.Audio;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>Everything that keeps sounding: engines, harvesting, repairs, wind and music.</summary>
public sealed class MatchAmbience(IMatchSession session, Sight sight, Motion motion)
{
    private const double LoopInterval = 0.15;
    private const double BattleSeconds = 14;
    private const double ShortestPiece = 40;
    private const double LongestPiece = 210;
    private static readonly string[] CalmMusic = ["music_open_dunes", "music_supply_lines"];
    private static readonly string[] BattleMusic = ["music_iron_storm", "music_shellfire"];

    private readonly Dictionary<string, List<Vector2>> _loops = new()
    {
        ["engine_scout_loop"] = [],
        ["engine_light_loop"] = [],
        ["engine_tank_loop"] = [],
        ["engine_heavy_loop"] = [],
        ["engine_skylift_loop"] = [],
        ["harvester_harvest_loop"] = [],
        ["repair_loop"] = [],
        ["build_construct_loop"] = [],
        ["sand_beast_rumble_loop"] = [],
    };

    private double _untilLoops;
    private double _sinceFight = BattleSeconds;
    private double _pieceAge = LongestPiece;
    private int _piece;
    private bool _battle;
    private bool _over;

    private World World => session.Simulation.World;

    public void Start() => GameAudio.Instance.Play("ambience_desert_wind");

    public void Fighting() => _sinceFight = 0;

    public void Advance(double delta)
    {
        AdvanceMusic(delta);
        _untilLoops -= delta;
        if (_untilLoops <= 0)
        {
            _untilLoops = LoopInterval;
            UpdateLoops();
        }
    }

    /// <summary>Sounds that belong to a change in a unit rather than to an event.</summary>
    public void AfterStep()
    {
        foreach (Unit unit in World.Units)
        {
            MotionTrack track = motion.Track(unit.Id);
            if (unit.HarvestPhase != track.HarvestPhase)
            {
                track.HarvestPhase = unit.HarvestPhase;
                if (unit.HarvestPhase == HarvestPhase.Unloading && sight.Sees(unit))
                {
                    GameAudio.Instance.Play("harvester_unload", Motion.ToPixels(unit.X, unit.Y));
                }
            }
            if (unit.PassengerId != track.PassengerId)
            {
                track.PassengerId = unit.PassengerId;
                if (sight.Sees(unit))
                {
                    GameAudio.Instance.Play("skylift_pickup", Motion.ToPixels(unit.X, unit.Y));
                }
            }
        }
    }

    private void AdvanceMusic(double delta)
    {
        if (World.Finished)
        {
            if (!_over)
            {
                _over = true;
                int seat = session.LocalSeat;
                bool lost = seat >= 0 && World.WinningTeam != World.Players[seat].Team;
                GameAudio.Instance.PlayMusic(lost ? "music_defeat" : "music_victory");
            }
            return;
        }
        _sinceFight += delta;
        _pieceAge += delta;
        bool battle = _sinceFight < BattleSeconds;
        if (_pieceAge > LongestPiece || (battle != _battle && _pieceAge > ShortestPiece))
        {
            _battle = battle;
            _pieceAge = 0;
            string[] pieces = battle ? BattleMusic : CalmMusic;
            GameAudio.Instance.PlayMusic(pieces[_piece++ % pieces.Length]);
        }
    }

    private void UpdateLoops()
    {
        foreach ((_, List<Vector2> places) in _loops)
        {
            places.Clear();
        }
        if (session.State == SessionState.Running)
        {
            CollectLoops();
        }
        foreach ((string sound, List<Vector2> places) in _loops)
        {
            GameAudio.Instance.SetLoop(sound, places);
        }
    }

    private void CollectLoops()
    {
        foreach (Unit unit in World.Units)
        {
            if (unit.IsCarried || unit.Def.IsInfantry || !sight.Sees(unit))
            {
                continue;
            }
            Vector2 place = Motion.ToPixels(unit.X, unit.Y);
            if (unit.HarvestPhase == HarvestPhase.Harvesting)
            {
                _loops["harvester_harvest_loop"].Add(place);
            }
            else if (unit.Def.IsAircraft || motion.Track(unit.Id).Moving)
            {
                _loops[EngineOf(unit)].Add(place);
            }
        }
        foreach (Building building in World.Buildings)
        {
            if (!sight.Sees(building))
            {
                continue;
            }
            Vector2 place = Motion.ToPixels(building.CenterX, building.CenterY);
            if (building.Repairing)
            {
                _loops["repair_loop"].Add(place);
            }
            if (building.PlacedTick > 0 && World.Tick - building.PlacedTick < 2 * WorldMath.TicksPerSecond)
            {
                _loops["build_construct_loop"].Add(place);
            }
        }
        foreach (SandBeast beast in World.Beasts)
        {
            if (sight.Sees(beast))
            {
                _loops["sand_beast_rumble_loop"].Add(Motion.ToPixels(beast.X, beast.Y));
            }
        }
    }

    private static string EngineOf(Unit unit) => unit.Def switch
    {
        { IsAircraft: true } => "engine_skylift_loop",
        { IsHarvester: true } or { DeploysInto: not null } => "engine_heavy_loop",
        { Kind: "scout" } => "engine_scout_loop",
        { Kind: "colossus_tank" } => "engine_heavy_loop",
        { CanCrush: true } => "engine_tank_loop",
        _ => "engine_light_loop",
    };
}
