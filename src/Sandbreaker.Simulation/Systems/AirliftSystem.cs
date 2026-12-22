using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>
/// Skylifts carry harvesters between the fields and the refinery without being told. In missions,
/// aircraft also bring soldiers and vehicles, let them out and fly away.
/// </summary>
internal sealed class AirliftSystem(Simulation sim)
{
    private const int WorthwhileTiles = 10;
    private const int LookInterval = 10;

    /// <summary>Time between two that get out of a landed aircraft.</summary>
    private const int UnloadTicks = 12;
    private const int UnloadRadius = 8;

    private World World => sim.World;

    public void Update()
    {
        foreach (Unit lift in World.Units)
        {
            if (lift.Order is UnitOrder.Land or UnitOrder.Leave)
            {
                UpdateLanding(lift);
                continue;
            }
            if (!lift.Def.CarriesHarvesters)
            {
                continue;
            }
            if (lift.IsDead)
            {
                DropWithCarrier(lift);
            }
            else if (lift.PassengerId != 0)
            {
                Carry(lift);
            }
            else if (lift.Order == UnitOrder.Transport)
            {
                Approach(lift);
            }
            else if (lift.Order == UnitOrder.Idle && (World.Tick + lift.Id) % LookInterval == 0)
            {
                FindPassenger(lift);
            }
        }
    }

    // ---- Landings

    /// <summary>
    /// Sends an aircraft in from a tile to land on another, let everybody out and leave the map at the
    /// third. Those aboard then attack towards their target, or guard the place when it is -1.
    /// </summary>
    public Unit SendLanding(int seat, UnitDef aircraft, int from, int to, int leave)
    {
        Unit lift = sim.SpawnUnit(seat, aircraft, from)!;
        lift.Order = UnitOrder.Land;
        lift.OrderCell = to;
        lift.GoalCell = to;
        lift.GuardCell = leave;
        lift.Facing = lift.TurretFacing =
            WorldMath.AngleOf(World.CellX(to) - World.CellX(from), World.CellY(to) - World.CellY(from));
        return lift;
    }

    /// <param name="target">Tile to attack, or -1.</param>
    public Unit Board(Unit lift, UnitDef def, int target)
    {
        Unit unit = sim.SpawnAboard(def, lift);
        unit.OrderCell = target;
        return unit;
    }

    private void UpdateLanding(Unit lift)
    {
        Unit? next = null;
        foreach (Unit unit in World.Units)
        {
            if (unit.CarrierId != lift.Id || unit.IsDead)
            {
                continue;
            }
            if (lift.IsDead)
            {
                sim.Combat.Kill(unit, -1);
                continue;
            }
            next ??= unit;
            (unit.X, unit.Y, unit.Cell) = (lift.X, lift.Y, lift.Cell);
            (unit.PreviousX, unit.PreviousY) = (lift.X, lift.Y);
        }
        if (lift.IsDead || lift.GoalCell >= 0)
        {
            return;
        }
        if (lift.Order == UnitOrder.Leave)
        {
            World.Scenario.Forget(lift.Id);
            Simulation.Consume(lift);
        }
        else if (next is null)
        {
            lift.Order = UnitOrder.Leave;
            lift.GoalCell = lift.GuardCell;
        }
        else if ((World.Tick + lift.Id) % UnloadTicks == 0)
        {
            LetOut(next, lift);
        }
    }

    private void LetOut(Unit unit, Unit lift)
    {
        int cell = sim.Movement.FindFreeCell(unit.Def, lift.Cell, UnloadRadius);
        if (cell < 0)
        {
            return;
        }
        int target = unit.OrderCell;
        unit.CarrierId = 0;
        unit.OrderCell = -1;
        unit.GuardCell = cell;
        unit.Facing = unit.TurretFacing = lift.Facing;
        sim.Movement.PlaceAt(unit, cell);
        if (target >= 0)
        {
            sim.Commands.Execute(GameCommand.Units(CommandType.AttackMove, unit.Owner, [unit.Id], World.CellX(target), World.CellY(target)));
        }
    }

    // ---- Harvesters

    private static int Destination(Unit harvester) =>
        harvester.HarvestPhase is HarvestPhase.ToField or HarvestPhase.ToRefinery ? harvester.GoalCell : -1;

    private bool WantsLift(Unit unit, Unit lift)
    {
        int goal = Destination(unit);
        return unit.Def.IsHarvester && unit.Owner == lift.Owner && !unit.IsDead && !unit.IsCarried && goal >= 0
            && sim.Movement.Paths.CellDistanceSquared(unit.Cell, goal) >= WorthwhileTiles * WorthwhileTiles;
    }

    private void FindPassenger(Unit lift)
    {
        Unit? best = null;
        long bestDistance = long.MaxValue;
        foreach (Unit unit in World.Units)
        {
            if (!WantsLift(unit, lift) || World.Units.Any(other => other != lift && other.Order == UnitOrder.Transport && other.OrderTarget == unit.Id))
            {
                continue;
            }
            long distance = sim.Movement.Paths.CellDistanceSquared(unit.Cell, lift.Cell);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = unit;
            }
        }
        if (best is not null)
        {
            lift.Order = UnitOrder.Transport;
            lift.OrderTarget = best.Id;
        }
    }

    private void Approach(Unit lift)
    {
        Unit? unit = World.FindUnit(lift.OrderTarget);
        if (unit is null || !WantsLift(unit, lift))
        {
            Finish(lift);
            return;
        }
        if (WorldMath.Distance(lift.X, lift.Y, unit.X, unit.Y) > WorldMath.TileSize)
        {
            lift.GoalCell = unit.Cell;
            return;
        }
        int destination = Destination(unit);
        sim.Movement.Release(unit);
        unit.NextCell = -1;
        MovementSystem.Halt(unit);
        unit.CarrierId = lift.Id;
        lift.PassengerId = unit.Id;
        lift.OrderCell = destination;
        lift.GoalCell = destination;
    }

    private void Carry(Unit lift)
    {
        Unit? unit = World.FindUnit(lift.PassengerId);
        if (unit is null)
        {
            lift.PassengerId = 0;
            Finish(lift);
            return;
        }
        (unit.PreviousX, unit.PreviousY) = (lift.PreviousX, lift.PreviousY);
        (unit.X, unit.Y) = (lift.X, lift.Y);
        unit.Facing = lift.Facing;
        unit.Cell = lift.Cell;
        if (lift.GoalCell >= 0)
        {
            return;
        }
        int cell = sim.Movement.FindFreeCell(unit.Def, lift.Cell, 8);
        if (cell < 0)
        {
            return;
        }
        unit.CarrierId = 0;
        lift.PassengerId = 0;
        sim.Movement.PlaceAt(unit, cell);
        Finish(lift);
    }

    private static void Finish(Unit lift)
    {
        lift.Order = UnitOrder.Idle;
        lift.OrderTarget = 0;
        lift.GoalCell = -1;
    }

    /// <summary>A harvester falls with the aircraft that carries it.</summary>
    private void DropWithCarrier(Unit lift)
    {
        if (World.FindUnit(lift.PassengerId) is { IsDead: false } passenger)
        {
            sim.Combat.Kill(passenger, -1);
        }
        lift.PassengerId = 0;
    }
}
