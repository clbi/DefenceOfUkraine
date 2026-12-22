using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>
/// Engineers dig trenches tile by tile. A trench belongs to nobody: it shelters whichever infantry
/// stands in it.
/// </summary>
internal sealed class TrenchSystem(Simulation sim)
{
    private const int WalkInterval = 5;

    private World World => sim.World;
    private TrenchRules? Rules => sim.Data.Rules.Trenches;

    public bool IsTrench(int cell) => Rules is { } rules && World.Trench[cell] >= rules.DigTicks;

    /// <summary>Infantry standing in a finished trench. On the way in or out it has no cover yet.</summary>
    public bool Shelters(Unit unit) => unit.Def.IsInfantry && unit.NextCell < 0 && !unit.IsCarried && IsTrench(unit.Cell);

    /// <summary>Open ground without a finished trench.</summary>
    public bool CanDig(int cell) =>
        Rules is { } rules && World.Trench[cell] < rules.DigTicks && World.BuildingAt[cell] == 0 && World.Foundation[cell] == 0
        && World.Terrain[cell] is Terrain.Rock or Terrain.Sand or Terrain.Dunes;

    public int RangeOf(Unit unit, WeaponDef weapon) =>
        Shelters(unit) ? WorldMath.Percent(weapon.Range, Rules!.RangePercent) : weapon.Range;

    /// <summary>Share of the damage that gets through to a unit.</summary>
    public int DamagePercent(Unit unit, WeaponDef weapon) =>
        Shelters(unit) && !Rules!.FullDamageFrom.Contains(weapon.Kind) ? Rules.DamagePercent : 100;

    /// <summary>
    /// The tiles of a trench between two tiles, each sharing an edge with the next. Cut off at the
    /// longest trench that one order may ask for.
    /// </summary>
    public List<int> Line(int from, int to)
    {
        int x = World.CellX(from), y = World.CellY(from);
        int stepsX = Math.Abs(World.CellX(to) - x), stepsY = Math.Abs(World.CellY(to) - y);
        int wayX = Math.Sign(World.CellX(to) - x), wayY = Math.Sign(World.CellY(to) - y);
        var line = new List<int> { from };
        int doneX = 0, doneY = 0;
        while (doneX + doneY < stepsX + stepsY && line.Count < (Rules?.MaxTiles ?? 0))
        {
            // Along whichever axis is furthest behind.
            if ((2 * doneX + 1) * stepsY < (2 * doneY + 1) * stepsX)
            {
                x += wayX;
                doneX++;
            }
            else
            {
                y += wayY;
                doneY++;
            }
            line.Add(World.CellOf(x, y));
        }
        return line;
    }

    /// <summary>The tile of the line this unit should dig next, or -1.</summary>
    private int NextTile(Unit unit, int from, int to)
    {
        int best = -1;
        long bestDistance = long.MaxValue;
        foreach (int cell in Line(from, to))
        {
            long distance = sim.Movement.Paths.CellDistanceSquared(unit.Cell, cell);
            if (distance < bestDistance && CanDig(cell) && sim.Movement.Paths.AreConnected(Pathfinder.ClassOf(unit.Def), unit.Cell, cell))
            {
                best = cell;
                bestDistance = distance;
            }
        }
        return best;
    }

    /// <summary>False when nothing of the line can be dug by this unit.</summary>
    public bool Order(Unit unit, int from, int to)
    {
        if (!unit.Def.CanCapture || NextTile(unit, from, to) < 0)
        {
            return false;
        }
        unit.Order = UnitOrder.Dig;
        unit.OrderCell = from;
        unit.OrderTarget = to;
        return true;
    }

    public void Update()
    {
        if (Rules is not { } rules)
        {
            return;
        }
        foreach (Unit unit in World.Units)
        {
            if (unit.Order != UnitOrder.Dig || unit.IsDead || unit.IsCarried || unit.NextCell >= 0)
            {
                continue;
            }
            int cell = NextTile(unit, unit.OrderCell, unit.OrderTarget);
            if (cell < 0)
            {
                unit.Order = UnitOrder.Idle;
                unit.OrderTarget = 0;
                unit.OrderCell = -1;
                unit.GuardCell = unit.Cell;
                MovementSystem.Halt(unit);
            }
            else if (sim.Movement.Paths.CellDistanceSquared(unit.Cell, cell) <= 2)
            {
                Dig(unit, cell, rules);
            }
            else if (unit.GoalCell < 0 || (World.Tick + unit.Id) % WalkInterval == 0)
            {
                sim.Movement.SetGoal(unit, cell);
            }
        }
    }

    private void Dig(Unit unit, int cell, TrenchRules rules)
    {
        MovementSystem.Halt(unit);
        int x = World.CellX(cell) * WorldMath.TileSize + WorldMath.HalfTile;
        int y = World.CellY(cell) * WorldMath.TileSize + WorldMath.HalfTile;
        unit.Facing = WorldMath.TurnTowards(unit.Facing, WorldMath.AngleOf(x - unit.X, y - unit.Y), unit.Def.TurnRate);
        if (++World.Trench[cell] == rules.DigTicks)
        {
            sim.Raise(SimEventType.TrenchDug, unit.Owner, unit.Id, 0, x, y);
        }
    }

    /// <summary>Tiles of the trench around a tile, the closest along the trench first.</summary>
    public List<int> Connected(int start, int limit)
    {
        var found = new List<int> { start };
        for (int i = 0; i < found.Count && found.Count < limit; i++)
        {
            int x = World.CellX(found[i]), y = World.CellY(found[i]);
            for (int direction = 0; direction < 8; direction++)
            {
                int nx = x + Pathfinder.StepX[direction], ny = y + Pathfinder.StepY[direction];
                if (World.InBounds(nx, ny) && IsTrench(World.CellOf(nx, ny)) && !found.Contains(World.CellOf(nx, ny)))
                {
                    found.Add(World.CellOf(nx, ny));
                }
            }
        }
        return found;
    }
}
