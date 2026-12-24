using Godot;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>Draws buildings, units, projectiles, the Maw and all effects, straight from the simulation.</summary>
public partial class EntityLayer(IMatchSession session, Sight sight, Motion motion, EffectList effects) : Node2D
{
    private const int BuildUpTicks = 30;
    private const int FirePoseTicks = 4;

    /// <summary>How high above the ground shots fly, in world pixels.</summary>
    public const float ShotHeight = 8;

    private static readonly Color Shadow = new(0.05f, 0.02f, 0.05f, 0.4f);
    private static readonly Color Contact = new(0.05f, 0.02f, 0.05f, 0.5f);
    private static readonly Vector2 ShadowOffset = new(3, 3);
    private static readonly Vector2 ShadowInAir = new(14, 18);
    private static readonly Color MemoryTint = new(0.8f, 0.8f, 0.85f);

    private readonly ArtLibrary _art = ArtLibrary.Instance;
    private readonly SpriteBatch _batch = new(ArtLibrary.Instance);
    private readonly List<Standing> _standing = [];
    private readonly HashSet<int> _manned = [];
    private float _time;

    private World World => session.Simulation.World;
    private GameData Data => session.Simulation.Data;

    public override void _Ready() => SpriteBatch.Prepare(this, _art.Filter);

    /// <summary>Redraws the part of the map in <paramref name="view"/>.</summary>
    public void Refresh(Rect2 view, double delta)
    {
        _time += (float)delta;
        _batch.Area = view;
        QueueRedraw();
    }

    public Color ColorOf(int owner) => _art.PlayerColor(World.Players[owner].Color);

    public override void _Draw()
    {
        _batch.Clear();
        effects.Draw(_batch, EffectLayer.Ground);
        CollectStanding();
        foreach (Standing thing in _standing)
        {
            DrawShadow(thing);
        }
        foreach (SandBeast beast in World.Beasts)
        {
            if (sight.Sees(beast))
            {
                DrawBeast(beast);
            }
        }
        foreach (Standing thing in _standing)
        {
            if (thing.Unit is not null)
            {
                DrawUnit(thing.Unit, thing.Place);
            }
            else if (thing.Def is null)
            {
                _batch.Add(thing.Sprite, thing.Frame, thing.Place, 0, Colors.White);
            }
            else
            {
                DrawBuilding(thing);
            }
        }
        foreach (Projectile shot in World.Projectiles)
        {
            DrawProjectile(shot);
        }
        foreach (Unit unit in World.Units)
        {
            if (unit.Def.IsAircraft && sight.Sees(unit))
            {
                DrawUnit(unit, motion.PositionOf(unit));
            }
        }
        effects.Draw(_batch, EffectLayer.High);
        _batch.Flush(this);
    }

    /// <summary>A building, a unit on the ground, or the bank in front of a manned trench. Place is the middle of the ground it stands on.</summary>
    private readonly record struct Standing(
        float Depth, int Id, Vector2 Place, Sprite Sprite, int Frame, Unit? Unit, BuildingDef? Def, Building? Live, int Owner, Vector2I Tile);

    /// <summary>
    /// Lists everything in view from back to front. A building stands at the bottom edge of its
    /// footprint, so units behind a tall one disappear behind it and units in front cover it.
    /// </summary>
    private void CollectStanding()
    {
        _standing.Clear();
        _manned.Clear();
        // Tall buildings reach into the view from below.
        Rect2 area = _batch.Area.Grow(TerrainView.TilePixels * 4);
        foreach (RememberedBuilding memory in sight.Remembered)
        {
            AddBuilding(Data.Buildings[memory.TypeIndex], memory.TileX, memory.TileY, memory.Owner, null);
        }
        foreach (Building building in World.Buildings)
        {
            if (sight.Sees(building))
            {
                AddBuilding(building.Def, building.TileX, building.TileY, building.Owner, building);
            }
        }
        foreach (Unit unit in World.Units)
        {
            if (unit.Def.IsAircraft || unit.IsCarried)
            {
                continue;
            }
            Vector2 place = motion.PositionOf(unit);
            if (area.HasPoint(place) && sight.Sees(unit))
            {
                _standing.Add(new Standing(place.Y, unit.Id, place, _art.Units[unit.Def.Id], 0, unit, null, null, unit.Owner, default));
                if (_art.TrenchFront is not null && session.Simulation.IsInTrench(unit) && _manned.Add(unit.Cell))
                {
                    AddTrenchFront(unit.Cell, _art.TrenchFront);
                }
            }
        }
        _standing.Sort(static (a, b) => a.Depth != b.Depth ? a.Depth.CompareTo(b.Depth) : a.Id.CompareTo(b.Id));

        void AddTrenchFront(int cell, Sprite front)
        {
            int x = World.CellX(cell), y = World.CellY(cell);
            int neighbors = (IsTrench(x, y - 1) ? 1 : 0) + (IsTrench(x + 1, y) ? 2 : 0) + (IsTrench(x, y + 1) ? 4 : 0) + (IsTrench(x - 1, y) ? 8 : 0);
            Vector2 center = new Vector2(x + 0.5f, y + 0.5f) * TerrainView.TilePixels;
            _standing.Add(new Standing((y + 1) * TerrainView.TilePixels, 0, center, front, neighbors, null, null, null, 0, new Vector2I(x, y)));
        }

        bool IsTrench(int x, int y) => World.InBounds(x, y) && session.Simulation.IsTrench(World.CellOf(x, y));

        void AddBuilding(BuildingDef def, int tileX, int tileY, int owner, Building? live)
        {
            const int tile = TerrainView.TilePixels;
            Vector2 center = new Vector2(tileX + def.Width / 2f, tileY + def.Height / 2f) * tile;
            if (!area.HasPoint(center) || !_art.Buildings.TryGetValue(def.Id, out Sprite? sprite))
            {
                return;
            }
            // The wall sheet has one cell for each set of neighbors.
            int frame = def.Role == BuildingRole.Wall ? WallMask(tileX, tileY) : 0;
            // Units drive onto a repair pad, so it is always under them.
            float depth = def.Role == BuildingRole.RepairPad ? float.MinValue : (tileY + def.Height) * tile;
            _standing.Add(new Standing(depth, live?.Id ?? 0, center, sprite, frame, null, def, live, owner, new Vector2I(tileX, tileY)));
        }
    }

    /// <summary>All shadows lie on the ground, so they come before everything that stands on it.</summary>
    private void DrawShadow(in Standing thing)
    {
        if (thing.Unit is { } hidden ? session.Simulation.IsInTrench(hidden) : thing.Def is null)
        {
            return;
        }
        float strength = thing.Unit is { Def.Cloaked: true } ? 0.3f : 1;
        if (thing.Unit is { } unit)
        {
            (int frame, float facing) = PoseOf(unit);
            if (thing.Sprite.Shadow is not null)
            {
                _batch.Add(thing.Sprite.Shadow, frame, thing.Place, facing, new Color(1, 1, 1, strength));
                return;
            }
            float blob = Selection.RadiusOf(unit.Def) * 3.2f / _art.Soft.Glow.Size.X;
            _batch.Add(_art.Soft.Glow, 0, thing.Place + new Vector2(2, 3), 0, Contact with { A = Contact.A * strength }, blob);
            _batch.Add(thing.Sprite, frame, thing.Place + ShadowOffset, facing, Shadow with { A = Shadow.A * strength });
            return;
        }
        if (IsUnderConstruction(thing.Live))
        {
            return;
        }
        if (thing.Sprite.Shadow is not null)
        {
            _batch.Add(thing.Sprite.Shadow, thing.Frame, thing.Place, 0, Colors.White);
            return;
        }
        for (int i = 2; i <= 8; i += 2)
        {
            // Several thin copies make one shadow that is darkest at the wall.
            _batch.Add(thing.Sprite, thing.Frame, thing.Place + new Vector2(i, i * 0.8f), 0, Shadow with { A = 0.14f });
        }
    }

    private bool IsUnderConstruction(Building? building) =>
        building is { PlacedTick: > 0 } && World.Tick - building.PlacedTick < BuildUpTicks;

    /// <summary>Frame and direction of a unit's body.</summary>
    private (int Frame, float Facing) PoseOf(Unit unit)
    {
        float facing = motion.FacingOf(unit.Id);
        if (!unit.Def.IsInfantry)
        {
            return (0, facing);
        }
        // Sheet order: idle, four walking frames, fire, dead.
        MotionTrack track = motion.Track(unit.Id);
        int frame = World.Tick - track.LastFireTick < FirePoseTicks ? 5
            : track.Moving ? 1 + track.WalkSteps * 8 / WorldMath.TicksPerSecond % 4 : 0;
        return (frame, track.Moving || unit.AttackTarget == 0 ? facing : motion.TurretOf(unit.Id));
    }

    /// <summary>1 at normal height, and less on the way to and from a landing place.</summary>
    private float HeightOf(Unit unit, Vector2 position)
    {
        const float climbTiles = 4;
        if (unit.Order is not (UnitOrder.Land or UnitOrder.Leave))
        {
            return 1;
        }
        Vector2 place = new Vector2(World.CellX(unit.OrderCell) + 0.5f, World.CellY(unit.OrderCell) + 0.5f) * TerrainView.TilePixels;
        // An airplane touches the ground some way before it stops.
        float rolling = unit.Def.LandingRun * 0.6f;
        return Mathf.Clamp((position.DistanceTo(place) / TerrainView.TilePixels - rolling) / climbTiles, 0, 1);
    }

    private void DrawUnit(Unit unit, Vector2 position)
    {
        Sprite sprite = _art.Units[unit.Def.Id];
        MotionTrack track = motion.Track(unit.Id);
        (int frame, float facing) = PoseOf(unit);
        Color color = Colors.White, team = ColorOf(unit.Owner);
        if (unit.Def.Cloaked)
        {
            color.A = team.A = 0.55f;
        }

        if (unit.Def.IsAircraft)
        {
            _batch.Add(sprite.Shadow ?? sprite, 0, position + ShadowInAir * HeightOf(unit, position), facing, sprite.Shadow is null ? Shadow : Colors.White);
            if (unit.PassengerId != 0 && World.FindUnit(unit.PassengerId) is { } passenger)
            {
                _batch.AddWithTeam(_art.Units[passenger.Def.Id], 0, position, facing, Colors.White, ColorOf(passenger.Owner));
            }
        }
        _batch.AddWithTeam(sprite, frame, position, facing, color, team, motion.SunkOf(unit));
        if (unit.Def.Cloaked)
        {
            Sprite shimmer = _art.Effects["shade_shimmer"];
            _batch.Add(shimmer, shimmer.FrameAt(_time + unit.Id), position, 0, Colors.White);
        }
        if (sprite.Top is { } turret)
        {
            float aim = unit.Def.TurretTurnRate > 0 ? motion.TurretOf(unit.Id) : facing;
            // The barrel kicks back for a moment after a shot.
            float recoil = Math.Max(0, 3 - (World.Tick - track.LastFireTick)) * 0.7f;
            _batch.AddWithTeam(turret, 0, position + turret.PivotOn(sprite, facing) - Vector2.FromAngle(aim) * recoil, aim, color, team);
        }
        if (unit.ConvertedTicks > 0)
        {
            Sprite gas = _art.Effects["gas_cloud"];
            _batch.Add(gas, gas.FrameAt(_time + unit.Id), position, 0, new Color(1, 1, 1, 0.45f), 0.6f);
        }
    }

    private void DrawBuilding(in Standing thing)
    {
        const int tile = TerrainView.TilePixels;
        (Sprite sprite, BuildingDef def, Building? live, Vector2 center) = (thing.Sprite, thing.Def!, thing.Live, thing.Place);
        Color tint = live is null ? MemoryTint : Colors.White, team = ColorOf(thing.Owner) * tint;
        if (IsUnderConstruction(live))
        {
            float built = (World.Tick - live!.PlacedTick + motion.Blend) / BuildUpTicks;
            _batch.AddWithTeam(sprite, thing.Frame, center, 0, tint with { A = built }, team with { A = built });
            Sprite scaffold = _art.Effects["scaffold"];
            for (int y = 0; y < def.Height; y++)
            {
                for (int x = 0; x < def.Width; x++)
                {
                    _batch.Add(scaffold, 0, new Vector2(thing.Tile.X + x + 0.5f, thing.Tile.Y + y + 0.5f) * tile, 0, new Color(1, 1, 1, 1 - built));
                }
            }
            return;
        }

        _batch.AddWithTeam(sprite, thing.Frame, center, 0, tint, team);
        bool powered = live is null || !def.NeedsPower || !World.Players[thing.Owner].LowPower;
        if (sprite.Top is { } top)
        {
            float angle = top.DegreesPerSecond > 0
                ? (powered && live is not null ? Mathf.DegToRad(top.DegreesPerSecond) * _time : 0.6f)
                : live is null ? 0 : motion.TurretOf(live.Id);
            _batch.AddWithTeam(top, 0, center + top.Pivot, angle, tint, team);
        }
        if (live is null)
        {
            return;
        }
        if (live.Repairing)
        {
            Sprite spark = _art.Effects["repair_spark"];
            for (int i = 0; i < def.Width; i++)
            {
                _batch.Add(spark, spark.FrameAt(_time + i * 0.4f), Scatter(live.Id + i * 31 + (int)(_time * 2) * 7, center, new Vector2(def.Width, def.Height) * tile * 0.7f), 0, Colors.White, 1.4f);
            }
        }
    }

    private void DrawProjectile(Projectile shot)
    {
        if (!sight.SeesPoint(shot.X, shot.Y) || _art.Weapons[Data.Weapons[shot.WeaponIndex].Id].Projectile is not { } sprite)
        {
            return;
        }
        Vector2 direction = new(shot.X - shot.PreviousX, shot.Y - shot.PreviousY);
        if (direction == Vector2.Zero)
        {
            direction = new Vector2(shot.TargetX - shot.X, shot.TargetY - shot.Y);
        }
        Vector2 position = motion.PositionOf(shot);
        _batch.Add(sprite, 0, position + new Vector2(3, 6), direction.Angle(), Shadow);
        _batch.Add(sprite, sprite.FrameAt(_time), position - new Vector2(0, ShotHeight), direction.Angle(), Colors.White);
    }

    private void DrawBeast(SandBeast beast)
    {
        Vector2 position = motion.PositionOf(beast);
        if (beast.Phase == SandBeastPhase.Surfacing)
        {
            // The ground caves in once, from the first sign until the bite.
            int left = beast.PhaseTicks * _art.BeastWarning.Frames / Math.Max(1, Data.Rules.SandBeast!.WarningTicks);
            _batch.Add(_art.BeastWarning, Math.Clamp(_art.BeastWarning.Frames - 1 - left, 0, _art.BeastWarning.Frames - 1), position, 0, Colors.White);
            return;
        }
        float direction = new Vector2(beast.X - beast.PreviousX, beast.Y - beast.PreviousY).Angle();
        _batch.Add(_art.BeastRipple, _art.BeastRipple.FrameAt(_time), position, direction, Colors.White);
    }

    private int WallMask(int x, int y)
    {
        return (IsWall(x, y - 1) ? 1 : 0) + (IsWall(x + 1, y) ? 2 : 0) + (IsWall(x, y + 1) ? 4 : 0) + (IsWall(x - 1, y) ? 8 : 0);

        bool IsWall(int wallX, int wallY) =>
            World.InBounds(wallX, wallY) && World.FindBuilding(World.BuildingAt[World.CellOf(wallX, wallY)]) is { Def.Role: BuildingRole.Wall };
    }

    /// <summary>A place inside an area that only depends on the seed.</summary>
    private static Vector2 Scatter(int seed, Vector2 center, Vector2 area)
    {
        uint hash = (uint)seed * 2654435761u;
        return center + new Vector2((hash >> 8 & 255) / 255f - 0.5f, (hash >> 20 & 255) / 255f - 0.5f) * area;
    }
}
