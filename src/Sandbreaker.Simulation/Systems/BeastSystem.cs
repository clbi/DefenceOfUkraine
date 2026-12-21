using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>The Maw swims through sand, follows vehicles and swallows them whole. Rock keeps it out.</summary>
internal sealed class BeastSystem(Simulation sim)
{
    private const int SenseInterval = 10;
    private const int WanderTiles = 16;

    private World World => sim.World;
    private SandBeastRules Rules => sim.Data.Rules.SandBeast;

    public void Update()
    {
        foreach (SandBeast beast in World.Beasts)
        {
            beast.PreviousX = beast.X;
            beast.PreviousY = beast.Y;
            switch (beast.Phase)
            {
                case SandBeastPhase.Wandering:
                    Wander(beast);
                    break;
                case SandBeastPhase.Hunting:
                    Hunt(beast);
                    break;
                case SandBeastPhase.Surfacing:
                    if (--beast.PhaseTicks <= 0)
                    {
                        Bite(beast);
                    }
                    break;
                default:
                    if (--beast.PhaseTicks <= 0)
                    {
                        Rest(beast);
                    }
                    break;
            }
        }
    }

    private bool IsSand(int cell) => World.Terrain[cell] is not (Terrain.Rock or Terrain.Mountain);

    private bool CanFeel(Unit unit) =>
        unit.Def.IsVehicle && !unit.IsDead && !unit.IsCarried && IsSand(unit.Cell)
        && (unit.NextCell >= 0 || unit.HarvestPhase == HarvestPhase.Harvesting);

    private void Wander(SandBeast beast)
    {
        if (beast.PhaseTicks > 0)
        {
            beast.PhaseTicks--;
        }
        else if ((World.Tick + beast.Id) % SenseInterval == 0 && Sense(beast) is { } prey)
        {
            beast.Phase = SandBeastPhase.Hunting;
            beast.TargetId = prey.Id;
            sim.Raise(SimEventType.BeastSighted, prey.Owner, prey.Id, 0, beast.X, beast.Y, prey.X, prey.Y);
            return;
        }
        if (!Swim(beast, beast.GoalX, beast.GoalY, Rules.Speed / 2))
        {
            int cell = World.CellAtWorld(beast.X, beast.Y);
            int x = World.CellX(cell) + World.Random.Range(-WanderTiles, WanderTiles);
            int y = World.CellY(cell) + World.Random.Range(-WanderTiles, WanderTiles);
            if (World.InBounds(x, y) && IsSand(World.CellOf(x, y)))
            {
                beast.GoalX = x * WorldMath.TileSize + WorldMath.HalfTile;
                beast.GoalY = y * WorldMath.TileSize + WorldMath.HalfTile;
            }
        }
    }

    private Unit? Sense(SandBeast beast)
    {
        Unit? best = null;
        long bestScore = 0;
        int radius = Rules.DetectionRadiusTiles * WorldMath.TileSize;
        foreach (Unit unit in World.Units)
        {
            if (!CanFeel(unit) || World.Beasts.Any(other => other != beast && other.TargetId == unit.Id))
            {
                continue;
            }
            int distance = WorldMath.Distance(beast.X, beast.Y, unit.X, unit.Y);
            if (distance > radius)
            {
                continue;
            }
            int weight = unit.Def.IsHarvester ? Rules.HarvesterWeight : Rules.VehicleWeight;
            long score = weight * 1_000_000L / (distance + 4 * WorldMath.TileSize);
            if (score > bestScore)
            {
                bestScore = score;
                best = unit;
            }
        }
        return best;
    }

    private void Hunt(SandBeast beast)
    {
        Unit? prey = World.FindUnit(beast.TargetId);
        if (prey is null || prey.IsDead || prey.IsCarried || !IsSand(prey.Cell))
        {
            LoseTrack(beast, 60);
            return;
        }
        if (WorldMath.Distance(beast.X, beast.Y, prey.X, prey.Y) <= Rules.KillRadiusTiles * WorldMath.TileSize)
        {
            beast.Phase = SandBeastPhase.Surfacing;
            beast.PhaseTicks = Rules.WarningTicks;
            sim.Raise(SimEventType.BeastSurfacing, prey.Owner, prey.Id, 0, beast.X, beast.Y, prey.X, prey.Y);
            return;
        }
        if (!Swim(beast, prey.X, prey.Y, Rules.Speed))
        {
            LoseTrack(beast, 200);
        }
    }

    private static void LoseTrack(SandBeast beast, int calmTicks)
    {
        beast.Phase = SandBeastPhase.Wandering;
        beast.PhaseTicks = calmTicks;
        beast.TargetId = 0;
        beast.GoalX = beast.X;
        beast.GoalY = beast.Y;
    }

    private void Bite(SandBeast beast)
    {
        Unit? prey = World.FindUnit(beast.TargetId);
        // A vehicle that drove away during the warning is safe.
        int reach = Rules.KillRadiusTiles * WorldMath.TileSize + WorldMath.HalfTile;
        if (prey is null || prey.IsDead || prey.IsCarried || !IsSand(prey.Cell)
            || WorldMath.Distance(beast.X, beast.Y, prey.X, prey.Y) > reach)
        {
            LoseTrack(beast, 100);
            return;
        }
        sim.Raise(SimEventType.BeastAte, prey.Owner, prey.Id, prey.TypeIndex, prey.X, prey.Y);
        sim.Combat.Kill(prey, -1);
        beast.Phase = SandBeastPhase.Digesting;
        beast.PhaseTicks = Rules.DigestTicks;
        beast.TargetId = 0;
    }

    /// <summary>Comes back to life somewhere else on the map.</summary>
    private void Rest(SandBeast beast)
    {
        for (int attempt = 0; attempt < 50; attempt++)
        {
            int cell = World.Random.Next(World.CellCount);
            if (IsSand(cell))
            {
                beast.X = beast.PreviousX = World.CellX(cell) * WorldMath.TileSize + WorldMath.HalfTile;
                beast.Y = beast.PreviousY = World.CellY(cell) * WorldMath.TileSize + WorldMath.HalfTile;
                break;
            }
        }
        LoseTrack(beast, 100);
    }

    /// <summary>Moves towards a point, sliding along rock. Returns false when it got nowhere.</summary>
    private bool Swim(SandBeast beast, int x, int y, int speed)
    {
        int distance = WorldMath.Distance(beast.X, beast.Y, x, y);
        if (distance <= speed)
        {
            return false;
        }
        int angle = WorldMath.AngleOf(x - beast.X, y - beast.Y);
        // Straight ahead first, then wider and wider to each side.
        for (int turn = 0; turn <= 320; turn += 64)
        {
            if (TryMove(angle + turn) || TryMove(angle - turn))
            {
                return true;
            }
        }
        return false;

        bool TryMove(int direction)
        {
            int nx = beast.X + WorldMath.Cos(direction) * speed / 1024, ny = beast.Y + WorldMath.Sin(direction) * speed / 1024;
            if (!World.InBounds(nx >> 10, ny >> 10) || !IsSand(World.CellOf(nx >> 10, ny >> 10)))
            {
                return false;
            }
            beast.X = nx;
            beast.Y = ny;
            return true;
        }
    }
}
