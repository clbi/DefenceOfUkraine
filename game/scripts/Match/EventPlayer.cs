using Godot;
using Sandbreaker.Game.Audio;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>Shows and sounds what happened in each step. The HUD takes care of alerts and announcements.</summary>
public sealed class EventPlayer(IMatchSession session, Sight sight, Motion motion, EffectList effects, Pyrotechnics fire)
{
    private const float MarkSeconds = 60;
    private const float TrackSeconds = 12;
    private const int TrackSpacing = 700;
    private static readonly Color Gas = new(0.45f, 0.85f, 0.3f, 0.35f);
    private static readonly Color SmokeTrail = new(0.8f, 0.78f, 0.75f);
    private readonly ArtLibrary _art = ArtLibrary.Instance;

    /// <summary>Raised when the viewed player shoots or is shot at.</summary>
    public event Action? Fighting;

    /// <summary>Raised with the place and strength of a blast that should shake the screen.</summary>
    public event Action<Vector2, float>? Shaken;

    private World World => session.Simulation.World;
    private GameData Data => session.Simulation.Data;

    public void AfterStep()
    {
        foreach (SimEvent happening in session.Simulation.Events)
        {
            Show(happening);
        }
        LeaveTracks();
        TrailShots();
        ShowDamage();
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
                fire.Light(target, 130, new Color(0.35f, 0.7f, 1, 0.6f), 0.35f, 0.3f);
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
                fire.Cloud(place, 26, 8, Gas, 1.8f);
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
            case SimEventType.TrenchDug when visible:
                Play("build_slab", place);
                Puff(place, 18, 5);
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
                fire.Cloud(place, 44, 16, Pyrotechnics.Sand with { A = 0.7f }, 1.8f);
                fire.Debris(place, 14, 1.6f, Pyrotechnics.Sand);
                Shaken?.Invoke(place, 1);
                Play("sand_beast_swallow", place);
                Play("sand_beast_dive", place);
                break;
        }
    }

    private void Fire(WeaponDef weapon, Vector2 from, Vector2 to, bool fromVisible, bool toVisible)
    {
        WeaponLook look = _art.Weapons[weapon.Id];
        float angle = (to - from).Angle();
        bool gun = weapon.ProjectileSpeed == 0 && weapon.Effect == WeaponEffect.None && look.Projectile is not null;
        Vector2 muzzle = from + Vector2.FromAngle(angle) * (gun ? 11 : 20) - new Vector2(0, gun ? EntityLayer.ShotHeight / 2 : EntityLayer.ShotHeight);
        if (fromVisible)
        {
            Play($"weapon_{weapon.Kind}", from);
            if (look.Muzzle is not null)
            {
                fire.Muzzle(muzzle, angle, gun ? 0.45f : weapon.Damage >= 100 ? 1.4f : 1);
            }
        }
        // Weapons without a projectile in the simulation still show a tracer.
        if (gun)
        {
            const float tracerSpeed = 1100;
            float seconds = Math.Max(0.03f, muzzle.DistanceTo(to) / tracerSpeed);
            fire.Tracer(muzzle, to, seconds);
            if (toVisible)
            {
                fire.Impact(to + Random(6), DustAt(to), seconds);
                Play("impact_bullet", to);
            }
        }
    }

    private void Hit(WeaponDef weapon, Vector2 place)
    {
        if (weapon.Kind == "hammerfall_warhead")
        {
            Play("explosion_hammerfall_warhead", place);
            fire.Explode(place, 3.2f, DustAt(place));
            Shaken?.Invoke(place, 3);
            for (int i = 0; i < 8; i++)
            {
                Vector2 spot = place + Random(70);
                fire.Explode(spot, 0.9f, DustAt(spot), 0.1f + i * 0.07f);
                Scorch(spot);
            }
            return;
        }
        if (weapon.Effect == WeaponEffect.Convert)
        {
            fire.Cloud(place, weapon.SplashRadius * Motion.WorldToPixels, 14, Gas, 3);
            return;
        }
        fire.Explode(place, weapon.Damage >= 100 ? 0.75f : 0.4f, DustAt(place));
        Play(IsSandAt(place) ? "impact_sand" : "impact_shell", place);
        if (weapon.SplashRadius > 0)
        {
            Scorch(place);
        }
    }

    private void DestroyUnit(UnitDef unit, int id, Vector2 place)
    {
        if (unit.IsInfantry)
        {
            LeaveBody(unit, id, place);
            fire.Dust(place, Vector2.Zero, 16, DustAt(place));
            Play("infantry_death", place);
            return;
        }
        bool heavy = unit.Armor == ArmorType.Heavy || unit.Cost >= 900;
        fire.Explode(place, heavy ? 1.25f : 0.95f, DustAt(place));
        for (int i = 0; i < 6; i++)
        {
            fire.Smoke(place + Random(6), 22, 2.4f, 0.4f + i * 0.35f);
        }
        Scorch(place);
        Shaken?.Invoke(place, heavy ? 0.6f : 0.3f);
        Play(heavy ? "explosion_vehicle_heavy" : "explosion_vehicle_light", place);
    }

    private void DestroyBuilding(BuildingDef building, Vector2 center)
    {
        const int tile = TerrainView.TilePixels;
        Sprite rubble = _art.Effects["rubble"];
        Vector2 corner = center - new Vector2(building.Width, building.Height) * (tile / 2);
        for (int y = 0; y < building.Height; y++)
        {
            for (int x = 0; x < building.Width; x++)
            {
                Vector2 spot = corner + new Vector2(x + 0.5f, y + 0.5f) * tile;
                effects.Mark(rubble, GD.RandRange(0, rubble.Frames - 1), spot, 0, MarkSeconds, Colors.White);
                fire.Explode(spot + Random(10), (float)GD.RandRange(0.6, 1.0), Pyrotechnics.Stone, (float)GD.RandRange(0.0, 0.7));
                fire.Debris(spot, 5, 1.3f, new Color(0.42f, 0.4f, 0.38f), 0.35f);
                for (int i = 0; i < 4; i++)
                {
                    fire.Smoke(spot + Random(10), 30, 3, 0.6f + i * 0.6f, 0.4f);
                }
            }
        }
        if (building.Width > 1)
        {
            fire.Explode(center, building.Width * 0.75f, Pyrotechnics.Stone, 0.35f);
            Shaken?.Invoke(center, building.Width * 0.5f);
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
        Puff(place, building.Width * 18, building.Width * 5);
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

    /// <summary>A cloud of dust from the ground.</summary>
    private void Puff(Vector2 center, float radius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 way = Random(1);
            fire.Dust(center + way * radius, way * 20, 26, DustAt(center), 0.45f);
        }
    }

    /// <summary>Vehicles leave tracks on sand and pull a trail of dust.</summary>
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
            if (!track.Moving || !sight.Sees(unit))
            {
                continue;
            }
            Vector2 place = Motion.ToPixels(unit.X, unit.Y), way = Vector2.FromAngle(Motion.ToRadians(unit.Facing));
            bool sand = IsSandAt(place);
            float width = Selection.RadiusOf(unit.Def);
            if (sand)
            {
                effects.Mark(_art.Effects["track_mark"], 0, place, way.Angle(), TrackSeconds, new Color(1, 1, 1, 0.6f));
            }
            fire.Dust(place - way * width * 0.9f, way * -8, width * 1.3f, DustAt(place), sand ? 0.42f : 0.14f);
        }
    }

    private void TrailShots()
    {
        foreach (Projectile shot in World.Projectiles)
        {
            WeaponDef weapon = Data.Weapons[shot.WeaponIndex];
            if (!sight.SeesPoint(shot.X, shot.Y) || _art.Weapons[weapon.Id].Projectile is not { } look)
            {
                continue;
            }
            bool missile = weapon.Kind == "hammerfall_warhead";
            if (missile || look == _art.Effects["rocket"])
            {
                Vector2 place = Motion.ToPixels(shot.X, shot.Y);
                fire.Dust(place, Vector2.Zero, missile ? 34 : 9, SmokeTrail, 0.5f);
            }
        }
    }

    /// <summary>Smoke below half health and fire below a quarter.</summary>
    private void ShowDamage()
    {
        foreach (Unit unit in World.Units)
        {
            if (unit.Def.IsVehicle && unit.Health * 2 <= unit.MaxHealth && (World.Tick + unit.Id) % 5 == 0 && !unit.IsCarried && sight.Sees(unit))
            {
                Burn(Motion.ToPixels(unit.X, unit.Y) + Random(4), 13, unit.Health * 4 <= unit.MaxHealth);
            }
        }
        foreach (Building building in World.Buildings)
        {
            if (building.Def.Role == BuildingRole.Wall || building.Health * 2 > building.MaxHealth || !sight.Sees(building))
            {
                continue;
            }
            // Each building burns at its own fixed spots.
            int spots = Math.Max(1, building.Def.Width * building.Def.Height / 2);
            int spot = (World.Tick + building.Id) % Math.Max(spots, 4);
            if (spot < spots)
            {
                uint seed = (uint)(building.Id * 31 + spot) * 2654435761u;
                Vector2 offset = new Vector2((seed >> 8 & 255) / 255f - 0.5f, (seed >> 20 & 255) / 255f - 0.5f) * 0.65f
                    * new Vector2(building.Def.Width, building.Def.Height) * TerrainView.TilePixels;
                Burn(Motion.ToPixels(building.CenterX, building.CenterY) + offset, 20, building.Health * 4 <= building.MaxHealth);
            }
        }
    }

    private void Burn(Vector2 place, float size, bool flames)
    {
        fire.Smoke(place, size, 1.8f, 0, flames ? 0.5f : 0.32f);
        if (flames)
        {
            fire.Flame(place);
        }
    }

    private Color DustAt(Vector2 place) => IsSandAt(place) ? Pyrotechnics.Sand : Pyrotechnics.Stone;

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
        return World.Terrain[World.CellAtWorld(world.X, world.Y)].IsSand();
    }

    private static Vector2 Random(float radius) =>
        Vector2.FromAngle((float)GD.RandRange(0, Math.Tau)) * (float)GD.RandRange(0.0, radius);

    private static void Play(string sound, Vector2 place) => GameAudio.Instance.Play(sound, place);
}
