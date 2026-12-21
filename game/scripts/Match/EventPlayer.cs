using Godot;
using Sandbreaker.Game.Audio;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>Shows and sounds what happened in each step. The HUD takes care of alerts and announcements.</summary>
public sealed class EventPlayer(IMatchSession session, Sight sight, Motion motion, EffectList effects)
{
    private const float MarkSeconds = 45;
    private const float TrackSeconds = 6;
    private const int TrackSpacing = 700;
    private readonly ArtLibrary _art = ArtLibrary.Instance;

    /// <summary>Raised when the viewed player shoots or is shot at.</summary>
    public event Action? Fighting;

    private World World => session.Simulation.World;
    private GameData Data => session.Simulation.Data;

    public void AfterStep()
    {
        foreach (SimEvent happening in session.Simulation.Events)
        {
            Show(happening);
        }
        LeaveTracks();
    }

    private void Show(SimEvent e)
    {
        Vector2 place = Motion.ToPixels(e.X, e.Y);
        Vector2 target = Motion.ToPixels(e.X2, e.Y2);
        bool visible = sight.SeesPoint(e.X, e.Y);
        switch (e.Type)
        {
            case SimEventType.WeaponFired:
                motion.Track(e.EntityId).LastFireTick = World.Tick;
                bool targetVisible = sight.SeesPoint(e.X2, e.Y2);
                if (visible || targetVisible)
                {
                    Fire(Data.Weapons[e.TypeIndex], place, target, visible, targetVisible);
                }
                if (e.Seat >= 0 && (sight.IsFriendly(e.Seat) || (targetVisible && IsOwnAt(e.X2, e.Y2))))
                {
                    Fighting?.Invoke();
                }
                break;
            case SimEventType.ProjectileHit when visible:
                Hit(Data.Weapons[e.TypeIndex], place);
                break;
            case SimEventType.SonicBlast when visible:
                effects.Fly(_art.Effects["resonance_wave"], place, target, 0.35f);
                break;
            case SimEventType.UnitDestroyed when visible:
                DestroyUnit(Data.Units[e.TypeIndex], e.EntityId, place);
                break;
            case SimEventType.UnitCrushed when visible:
                LeaveBody(Data.Units[e.TypeIndex], e.EntityId, place);
                Play("infantry_crushed", place);
                break;
            case SimEventType.BuildingDestroyed when visible:
                DestroyBuilding(Data.Buildings[e.TypeIndex], place);
                break;
            case SimEventType.UnitConverted when visible:
                effects.Play(_art.Effects["gas_cloud"], place, duration: 1.5f);
                break;
            case SimEventType.MissileLaunched:
                Play("power_hammerfall_siren", place);
                Play("weapon_hammerfall_warhead", place);
                if (visible)
                {
                    Puff(place, 40, 10);
                }
                break;
            case SimEventType.BuildingPlaced when visible:
                PlaceBuilding(Data.Buildings[e.TypeIndex], place);
                break;
            case SimEventType.BuildingSold when visible:
                Puff(place, 40, 8);
                Play("building_sold", place);
                break;
            case SimEventType.BuildingCaptured when visible:
                Play("building_captured", place);
                break;
            case SimEventType.DeliveryArrived when visible:
                Play("spaceport_delivery", place);
                break;
            case SimEventType.BeastSurfacing when visible:
                Play("sand_beast_emerge", place);
                break;
            case SimEventType.BeastAte when visible:
                effects.Play(_art.BeastBite, place);
                Play("sand_beast_swallow", place);
                Play("sand_beast_dive", place);
                break;
        }
    }

    private void Fire(WeaponDef weapon, Vector2 from, Vector2 to, bool fromVisible, bool toVisible)
    {
        WeaponLook look = _art.Weapons[weapon.Id];
        float angle = (to - from).Angle();
        Vector2 muzzle = from + Vector2.FromAngle(angle) * 14;
        if (fromVisible)
        {
            Play($"weapon_{weapon.Id}", from);
            if (look.Muzzle is not null)
            {
                effects.Play(look.Muzzle, muzzle, rotation: angle);
            }
        }
        // Weapons without a projectile in the simulation still show a tracer.
        if (weapon.ProjectileSpeed == 0 && weapon.Effect == WeaponEffect.None && look.Projectile is not null)
        {
            const float tracerSpeed = 1100;
            float seconds = Math.Max(0.03f, muzzle.DistanceTo(to) / tracerSpeed);
            effects.Fly(look.Projectile, muzzle, to, seconds);
            if (toVisible && look.Impact is not null)
            {
                Vector2 spread = new((float)GD.RandRange(-5.0, 5.0), (float)GD.RandRange(-5.0, 5.0));
                effects.Play(look.Impact, to + spread, delay: seconds);
                Play("impact_bullet", to);
            }
        }
    }

    private void Hit(WeaponDef weapon, Vector2 place)
    {
        if (_art.Weapons[weapon.Id].Impact is { } impact)
        {
            float scale = weapon.Id == "hammerfall_warhead" ? 2 : 1;
            effects.Play(impact, place, scale: scale, duration: impact.Loop ? 2 : 0);
        }
        if (weapon.Id == "hammerfall_warhead")
        {
            Play("explosion_hammerfall_warhead", place);
            for (int i = 0; i < 6; i++)
            {
                Scorch(place + Random(50));
            }
        }
        else if (weapon.Damage > 0)
        {
            Play(IsSandAt(place) ? "impact_sand" : "impact_shell", place);
            if (weapon.SplashRadius > 0)
            {
                Scorch(place);
            }
        }
    }

    private void DestroyUnit(UnitDef unit, int id, Vector2 place)
    {
        if (unit.IsInfantry)
        {
            LeaveBody(unit, id, place);
            Play("infantry_death", place);
            return;
        }
        bool heavy = unit.Armor == ArmorType.Heavy || unit.Cost >= 900;
        effects.Play(_art.Effects[heavy ? "explosion_large" : "explosion_medium"], place, scale: heavy ? 0.75f : 1);
        Puff(place, 14, 3);
        Scorch(place);
        Play(heavy ? "explosion_vehicle_heavy" : "explosion_vehicle_light", place);
    }

    private void DestroyBuilding(BuildingDef building, Vector2 center)
    {
        const int tile = TerrainView.TilePixels;
        Sprite rubble = _art.Effects["rubble"], blast = _art.Effects["explosion_medium"];
        Vector2 corner = center - new Vector2(building.Width, building.Height) * (tile / 2);
        for (int y = 0; y < building.Height; y++)
        {
            for (int x = 0; x < building.Width; x++)
            {
                Vector2 spot = corner + new Vector2(x + 0.5f, y + 0.5f) * tile;
                effects.Mark(rubble, GD.RandRange(0, rubble.Frames - 1), spot, 0, MarkSeconds, Colors.White);
                effects.Play(blast, spot + Random(8), delay: (float)GD.RandRange(0.0, 0.5));
            }
        }
        if (building.Width > 1)
        {
            effects.Play(_art.Effects["explosion_large"], center, delay: 0.2f, scale: building.Width * 0.5f);
        }
        Play(building.Role == BuildingRole.Wall ? "explosion_vehicle_light" : "explosion_building", center);
    }

    private void PlaceBuilding(BuildingDef building, Vector2 place)
    {
        Play(building.Role switch
        {
            BuildingRole.Foundation => "build_slab",
            BuildingRole.FabricationHub => "base_crawler_deploy",
            _ => "build_place",
        }, place);
        Puff(place, building.Width * 18, building.Width * 4);
    }

    /// <summary>The last frame of an infantry sheet is the fallen soldier.</summary>
    private void LeaveBody(UnitDef unit, int id, Vector2 place)
    {
        Sprite sprite = _art.Units[unit.Id];
        effects.Mark(sprite, sprite.Frames - 1, place, motion.FacingOf(id), 12, Colors.White);
    }

    private void Scorch(Vector2 place)
    {
        Sprite scorch = _art.Effects["scorch"];
        effects.Mark(scorch, GD.RandRange(0, scorch.Frames - 1), place, (float)GD.RandRange(0, Math.Tau), MarkSeconds, new Color(1, 1, 1, 0.7f));
    }

    private void Puff(Vector2 center, float radius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            effects.Play(_art.Effects["dust"], center + Random(radius), EffectLayer.Low, delay: i * 0.03f, scale: 1.4f);
        }
    }

    /// <summary>Vehicles leave tracks and dust in the sand, and rockets leave smoke.</summary>
    private void LeaveTracks()
    {
        foreach (Unit unit in World.Units)
        {
            if (!unit.Def.IsVehicle || unit.IsCarried)
            {
                continue;
            }
            MotionTrack track = motion.Track(unit.Id);
            if (WorldMath.DistanceSquared(unit.X, unit.Y, track.LastTrackX, track.LastTrackY) < TrackSpacing * TrackSpacing)
            {
                continue;
            }
            (track.LastTrackX, track.LastTrackY) = (unit.X, unit.Y);
            Terrain ground = World.Terrain[World.CellAtWorld(unit.X, unit.Y)];
            if (track.Moving && ground is not (Terrain.Rock or Terrain.Mountain) && sight.Sees(unit))
            {
                Vector2 place = Motion.ToPixels(unit.X, unit.Y);
                float facing = Motion.ToRadians(unit.Facing);
                effects.Mark(_art.Effects["track_mark"], 0, place, facing, TrackSeconds, new Color(1, 1, 1, 0.6f));
                effects.Play(_art.Effects["dust"], place - Vector2.FromAngle(facing) * 14, EffectLayer.Low);
            }
        }
        if (World.Tick % 2 == 0)
        {
            foreach (Projectile shot in World.Projectiles)
            {
                if (sight.SeesPoint(shot.X, shot.Y)
                    && _art.Weapons[Data.Weapons[shot.WeaponIndex].Id].Projectile is { } look
                    && (look == _art.Effects["rocket"] || look == _art.Effects["hammerfall_missile"]))
                {
                    effects.Play(_art.Effects["smoke"], Motion.ToPixels(shot.X, shot.Y), EffectLayer.Low, scale: 0.6f);
                }
            }
        }
    }

    private bool IsOwnAt(int worldX, int worldY)
    {
        foreach (Unit unit in World.Units)
        {
            if (unit.Owner == sight.Seat && WorldMath.DistanceSquared(unit.X, unit.Y, worldX, worldY) < WorldMath.TileSize * WorldMath.TileSize)
            {
                return true;
            }
        }
        return World.FindBuilding(World.BuildingAt[World.CellAtWorld(worldX, worldY)])?.Owner == sight.Seat;
    }

    private bool IsSandAt(Vector2 place)
    {
        Vector2I world = Motion.ToWorld(place);
        return World.Terrain[World.CellAtWorld(world.X, world.Y)] is not (Terrain.Rock or Terrain.Mountain);
    }

    private static Vector2 Random(float radius) =>
        Vector2.FromAngle((float)GD.RandRange(0, Math.Tau)) * (float)GD.RandRange(0.0, radius);

    private static void Play(string sound, Vector2 place) => GameAudio.Instance.Play(sound, place);
}
