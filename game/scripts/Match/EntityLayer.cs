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
    private static readonly Color Shadow = new(0, 0, 0, 0.3f);
    private static readonly Color MemoryTint = new(0.8f, 0.8f, 0.85f);

    private readonly ArtLibrary _art = ArtLibrary.Instance;
    private readonly SpriteBatch _batch = new(ArtLibrary.Instance);
    private readonly Sprite?[] _walls = new Sprite?[16];
    private float _time;

    private World World => session.Simulation.World;
    private GameData Data => session.Simulation.Data;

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
        foreach (RememberedBuilding memory in sight.Remembered)
        {
            DrawBuilding(Data.Buildings[memory.TypeIndex], memory.TileX, memory.TileY, memory.Owner, MemoryTint, null);
        }
        foreach (Building building in World.Buildings)
        {
            if (sight.Sees(building))
            {
                DrawBuilding(building.Def, building.TileX, building.TileY, building.Owner, Colors.White, building);
            }
        }
        foreach (SandBeast beast in World.Beasts)
        {
            if (sight.Sees(beast))
            {
                DrawBeast(beast);
            }
        }
        DrawUnits(UnitCategory.Infantry);
        DrawUnits(UnitCategory.Vehicle);
        effects.Draw(_batch, EffectLayer.Low);
        foreach (Projectile shot in World.Projectiles)
        {
            DrawProjectile(shot);
        }
        DrawUnits(UnitCategory.Aircraft);
        effects.Draw(_batch, EffectLayer.High);
        _batch.Flush(this);
    }

    private void DrawUnits(UnitCategory category)
    {
        foreach (Unit unit in World.Units)
        {
            if (unit.Def.Category == category && !unit.IsCarried && sight.Sees(unit))
            {
                DrawUnit(unit, motion.PositionOf(unit));
            }
        }
    }

    private void DrawUnit(Unit unit, Vector2 position)
    {
        Sprite sprite = _art.Units[unit.Def.Id];
        MotionTrack track = motion.Track(unit.Id);
        float facing = motion.FacingOf(unit.Id);
        Color color = Colors.White, team = ColorOf(unit.Owner);
        int frame = 0;
        if (unit.Def.IsInfantry)
        {
            // Sheet order: idle, four walking frames, fire, dead.
            frame = World.Tick - track.LastFireTick < FirePoseTicks ? 5 : track.Moving ? 1 + track.WalkSteps * 8 / WorldMath.TicksPerSecond % 4 : 0;
            facing = track.Moving || unit.AttackTarget == 0 ? facing : motion.TurretOf(unit.Id);
        }
        if (unit.Def.Cloaked)
        {
            color.A = team.A = 0.55f;
        }

        if (unit.Def.IsAircraft)
        {
            _batch.Add(sprite, 0, position + new Vector2(14, 18), facing, Shadow);
            if (unit.PassengerId != 0 && World.FindUnit(unit.PassengerId) is { } passenger)
            {
                _batch.AddWithTeam(_art.Units[passenger.Def.Id], 0, position, facing, Colors.White, ColorOf(passenger.Owner));
            }
        }
        else
        {
            _batch.Add(sprite, frame, position + new Vector2(2, 2), facing, unit.Def.Cloaked ? Shadow with { A = 0.1f } : Shadow);
        }
        _batch.AddWithTeam(sprite, frame, position, facing, color, team);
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
            _batch.AddWithTeam(turret, 0, position + turret.Pivot.Rotated(facing) - Vector2.FromAngle(aim) * recoil, aim, color, team);
        }
        if (unit.ConvertedTicks > 0)
        {
            Sprite gas = _art.Effects["gas_cloud"];
            _batch.Add(gas, gas.FrameAt(_time + unit.Id), position, 0, new Color(1, 1, 1, 0.45f), 0.6f);
        }
        DrawDamage(unit.Id, unit.Health, unit.MaxHealth, position, unit.Def.IsVehicle ? 0.8f : 0);
    }

    private void DrawBuilding(BuildingDef def, int tileX, int tileY, int owner, Color tint, Building? live)
    {
        if (!_art.Buildings.TryGetValue(def.Id, out Sprite? sprite))
        {
            return;
        }
        const int tile = TerrainView.TilePixels;
        Vector2 size = new(def.Width * tile, def.Height * tile);
        Vector2 center = new Vector2(tileX * tile, tileY * tile) + size / 2;
        Color team = ColorOf(owner) * tint;
        if (def.Role == BuildingRole.Wall)
        {
            // The wall sheet is a 4x4 grid instead of a row.
            int mask = WallMask(tileX, tileY);
            sprite = _walls[mask] ??= GridCell(sprite, mask % 4, mask / 4);
        }

        int age = live is null ? BuildUpTicks : World.Tick - live.PlacedTick;
        if (age < BuildUpTicks && live!.PlacedTick > 0)
        {
            float built = (age + motion.Blend) / BuildUpTicks;
            _batch.AddWithTeam(sprite, 0, center, 0, tint with { A = built }, team with { A = built });
            Sprite scaffold = _art.Effects["scaffold"];
            for (int y = 0; y < def.Height; y++)
            {
                for (int x = 0; x < def.Width; x++)
                {
                    _batch.Add(scaffold, 0, new Vector2((tileX + x + 0.5f) * tile, (tileY + y + 0.5f) * tile), 0, new Color(1, 1, 1, 1 - built));
                }
            }
            return;
        }

        _batch.AddWithTeam(sprite, 0, center, 0, tint, team);
        bool powered = live is null || !def.NeedsPower || !World.Players[owner].LowPower;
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
                _batch.Add(spark, spark.FrameAt(_time + i * 0.4f), Scatter(live.Id + i * 31 + (int)(_time * 2) * 7, center, size * 0.7f), 0, Colors.White, 1.4f);
            }
        }
        if (def.Role != BuildingRole.Wall)
        {
            DrawDamage(live.Id, live.Health, live.MaxHealth, center, def.Width * 0.9f);
        }
    }

    /// <summary>Smoke below half health and fire below a quarter.</summary>
    private void DrawDamage(int id, int health, int maxHealth, Vector2 center, float size)
    {
        if (size <= 0 || health * 2 > maxHealth)
        {
            return;
        }
        Sprite smoke = _art.Effects["smoke"], fire = _art.Effects["fire"];
        bool burning = health * 4 <= maxHealth;
        int spots = size > 1.5f ? 3 : 1;
        for (int i = 0; i < spots; i++)
        {
            Vector2 spot = spots == 1 ? center : Scatter(id + i * 17, center, new Vector2(size, size) * 22);
            float phase = _time + id * 0.37f + i * 0.5f;
            if (burning)
            {
                _batch.Add(fire, fire.FrameAt(phase), spot, 0, Colors.White);
            }
            float age = phase % smoke.Duration;
            _batch.Add(smoke, smoke.FrameAt(age), spot + new Vector2(age * 8, -age * 22), 0, new Color(1, 1, 1, 0.8f));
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
        _batch.Add(sprite, sprite.FrameAt(_time), position, direction.Angle(), Colors.White);
    }

    private void DrawBeast(SandBeast beast)
    {
        Vector2 position = motion.PositionOf(beast);
        if (beast.Phase == SandBeastPhase.Surfacing)
        {
            _batch.Add(_art.BeastWarning, (int)(_time * _art.BeastWarning.Fps) % _art.BeastWarning.Frames, position, 0, Colors.White);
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

    private static Sprite GridCell(Sprite sheet, int column, int row) => new()
    {
        Origin = sheet.Origin + new Vector2(column, row) * sheet.Size,
        Size = sheet.Size,
        Team = sheet.Team is { } team ? GridCell(team, column, row) : null,
    };

    /// <summary>A place inside an area that only depends on the seed.</summary>
    private static Vector2 Scatter(int seed, Vector2 center, Vector2 area)
    {
        uint hash = (uint)seed * 2654435761u;
        return center + new Vector2((hash >> 8 & 255) / 255f - 0.5f, (hash >> 20 & 255) / 255f - 0.5f) * area;
    }
}
