using Godot;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>The commands a click would give, and how to show that to the player.</summary>
public sealed record OrderPlan(IReadOnlyList<GameCommand> Commands, string Cursor, string? Marker, string? Voice)
{
    public static readonly OrderPlan Nothing = new([], "default", null, null);
}

/// <summary>Works out what a right click means for the current selection. Changes nothing.</summary>
public sealed class OrderPlanner(IMatchSession session, Sight sight, Selection selection)
{
    private Simulation.Simulation Simulation => session.Simulation;
    private World World => Simulation.World;
    private int Seat => session.LocalSeat;

    public bool CanCommand => Seat >= 0 && !World.Finished && World.Players[Seat].IsAlive;

    public OrderPlan PlanAt(Vector2 point)
    {
        Vector2I tile = Motion.ToTile(point);
        if (!CanCommand || !World.InBounds(tile.X, tile.Y))
        {
            return OrderPlan.Nothing;
        }
        if (selection.OwnBuilding is { } factory)
        {
            return HasRally(factory.Def)
                ? new OrderPlan([GameCommand.Building(CommandType.SetRally, Seat, factory.Id, tile.X, tile.Y)], "move", "order_move", null)
                : OrderPlan.Nothing;
        }
        List<Unit> units = [.. selection.OwnUnits];
        if (units.Count == 0)
        {
            return OrderPlan.Nothing;
        }

        Unit? unit = selection.UnitAt(point);
        Building? building = unit is null ? selection.BuildingAt(point) : null;
        int cell = World.CellOf(tile.X, tile.Y);
        if (unit is not null && !World.AreAllies(Seat, unit.Owner))
        {
            return Split(units, member => CanHit(member, unit.Def), CommandType.Attack, unit.Id, tile, "attack", "order_attack", "attack");
        }
        if (building is not null && !World.AreAllies(Seat, building.Owner))
        {
            return PlanAgainst(building, units, tile);
        }
        if (unit is null && building is null && sight.RememberedAt(tile.X, tile.Y) is not null)
        {
            return Split(units, member => member.Def.WeaponDef is not null, CommandType.AttackMove, 0, tile, "attack", "order_attack", "attack");
        }
        if (building?.Owner == Seat && building.Def.Role == BuildingRole.Refinery && units.Any(member => member.Def.IsHarvester))
        {
            return Split(units, member => member.Def.IsHarvester, CommandType.ReturnCargo, building.Id, tile, "harvest", "order_harvest", "move");
        }
        if (building?.Owner == Seat && building.Def.Role == BuildingRole.RepairPad && units.Any(member => member.Def.IsVehicle))
        {
            return Split(units, member => member.Def.IsVehicle, CommandType.Repair, building.Id, tile, "repair", "order_move", "move");
        }
        if (unit is not null && units.Count == 1 && unit == units[0] && unit.Def.DeployDef is not null)
        {
            return PlanDeploy(units);
        }
        if (Simulation.IsCrystal(cell) && sight.IsExplored(cell) && units.Any(member => member.Def.IsHarvester))
        {
            return Split(units, member => member.Def.IsHarvester, CommandType.Harvest, 0, tile, "harvest", "order_harvest", "harvest");
        }
        bool reachable = !sight.IsExplored(cell) || units.Any(member => Simulation.CanEnter(member.Def, tile.X, tile.Y));
        return new OrderPlan(
            [GameCommand.Units(CommandType.Move, Seat, units.Select(member => member.Id), tile.X, tile.Y)],
            reachable ? "move" : "forbidden", "order_move", VoiceOf(units, "move"));
    }

    /// <summary>Moves there and fights everything on the way. A click on an enemy attacks it.</summary>
    public OrderPlan PlanAttackMove(Vector2 point)
    {
        Vector2I tile = Motion.ToTile(point);
        List<Unit> units = [.. selection.OwnUnits];
        if (!CanCommand || units.Count == 0 || !World.InBounds(tile.X, tile.Y))
        {
            return OrderPlan.Nothing;
        }
        int target = selection.UnitAt(point) is { } unit ? unit.Owner : selection.BuildingAt(point)?.Owner ?? Seat;
        if (!World.AreAllies(Seat, target))
        {
            return PlanAt(point);
        }
        return Split(units, member => member.Def.WeaponDef is not null, CommandType.AttackMove, 0, tile, "attack_move", "order_attack", "attack");
    }

    public OrderPlan PlanDeploy(IReadOnlyList<Unit> units)
    {
        List<int> crawlers = [.. units.Where(unit => unit.Def.DeployDef is not null).Select(unit => unit.Id)];
        return !CanCommand || crawlers.Count == 0 ? OrderPlan.Nothing
            : new OrderPlan([GameCommand.Units(CommandType.Deploy, Seat, crawlers)], "deploy", null, null);
    }

    public bool CanDig => CanCommand && Simulation.Data.Rules.Trenches is not null && selection.OwnUnits.Any(unit => unit.Def.CanCapture);

    /// <summary>
    /// The trench between two tiles. With a single tile it is a short one across the way from the
    /// engineers, so that it faces what lies beyond.
    /// </summary>
    public IReadOnlyList<int> TrenchBetween(Vector2I from, Vector2I to)
    {
        if (!CanDig || !World.InBounds(from.X, from.Y) || !World.InBounds(to.X, to.Y))
        {
            return [];
        }
        if (from == to && selection.Center() is { } engineers)
        {
            Vector2I way = to - Motion.ToTile(engineers);
            Vector2I side = Math.Abs(way.X) >= Math.Abs(way.Y) ? Vector2I.Down : Vector2I.Right;
            (from, to) = (Inside(to - side), Inside(to + side));
        }
        return Simulation.TrenchLine(World.CellOf(from.X, from.Y), World.CellOf(to.X, to.Y));

        Vector2I Inside(Vector2I tile) => tile.Clamp(Vector2I.Zero, new Vector2I(World.Width - 1, World.Height - 1));
    }

    public OrderPlan PlanDig(IReadOnlyList<int> line)
    {
        if (!CanDig || !line.Any(cell => sight.IsExplored(cell) && Simulation.CanDig(cell)))
        {
            return OrderPlan.Nothing with { Cursor = "forbidden" };
        }
        GameCommand command = GameCommand.Units(CommandType.Dig, Seat,
            selection.OwnUnits.Where(unit => unit.Def.CanCapture).Select(unit => unit.Id), World.CellX(line[0]), World.CellY(line[0]));
        command.Amount = line[^1];
        return new OrderPlan([command], "deploy", "order_move", "voice_engineer_move");
    }

    /// <summary>Whether the selected building can be told where its new units go.</summary>
    public bool CanSetRally => CanCommand && selection.OwnBuilding is { } building && HasRally(building.Def);

    public bool HasRally(BuildingDef building) =>
        building.Role == BuildingRole.Spaceport || Simulation.Data.Units.Any(unit => unit.ProducerDef == building);

    /// <summary>Name of the crew that answers for a unit, as in the voice file names.</summary>
    public static string CrewOf(UnitDef unit) =>
        unit.CanCapture ? "engineer" : unit.IsHarvester ? "harvester" : unit.IsAircraft ? "skylift" : unit.IsInfantry ? "infantry" : "vehicle";

    private OrderPlan PlanAgainst(Building building, List<Unit> units, Vector2I tile)
    {
        bool capturable = building.Def.Role != BuildingRole.Wall;
        List<int> engineers = [.. units.Where(unit => unit.Def.CanCapture && capturable).Select(unit => unit.Id)];
        if (engineers.Count == 0)
        {
            return Split(units, unit => unit.Def.WeaponDef is { TargetsGround: true }, CommandType.Attack, building.Id, tile, "attack", "order_attack", "attack");
        }
        List<GameCommand> commands = [GameCommand.Units(CommandType.Capture, Seat, engineers, target: building.Id)];
        List<Unit> others = [.. units.Where(unit => !unit.Def.CanCapture)];
        if (others.Count == 0)
        {
            return new OrderPlan(commands, "capture", "order_attack", "voice_engineer_attack");
        }
        OrderPlan rest = Split(others, unit => unit.Def.WeaponDef is { TargetsGround: true }, CommandType.Attack, building.Id, tile, "attack", "order_attack", "attack");
        return rest with { Commands = [.. commands, .. rest.Commands] };
    }

    /// <summary>Gives the order to the units that can follow it and lets the others drive along.</summary>
    private OrderPlan Split(List<Unit> units, Predicate<Unit> able, CommandType type, int target, Vector2I tile,
        string cursor, string marker, string voice)
    {
        List<Unit> doers = units.FindAll(able);
        if (doers.Count == 0)
        {
            return new OrderPlan([GameCommand.Units(CommandType.Move, Seat, units.Select(unit => unit.Id), tile.X, tile.Y)],
                "move", "order_move", VoiceOf(units, "move"));
        }
        List<GameCommand> commands = [GameCommand.Units(type, Seat, doers.Select(unit => unit.Id), tile.X, tile.Y, target)];
        if (doers.Count < units.Count)
        {
            commands.Add(GameCommand.Units(CommandType.Move, Seat, units.Where(unit => !able(unit)).Select(unit => unit.Id), tile.X, tile.Y));
        }
        return new OrderPlan(commands, cursor, marker, VoiceOf(doers, voice));
    }

    private static bool CanHit(Unit unit, UnitDef target) =>
        unit.Def.WeaponDef is { } weapon && (target.IsAircraft ? weapon.TargetsAir : weapon.TargetsGround);

    /// <summary>The line of the most common crew.</summary>
    private static string VoiceOf(List<Unit> units, string order) =>
        $"voice_{units.GroupBy(unit => CrewOf(unit.Def)).OrderByDescending(crew => crew.Count()).First().Key}_{order}";
}
