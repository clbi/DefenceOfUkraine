using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>
/// Checks and carries out commands. Nothing in a command is trusted: a player can only touch what
/// that player owns and sees, whatever the network delivers.
/// </summary>
internal sealed class CommandSystem(Simulation sim)
{
    private World World => sim.World;

    public void Execute(GameCommand command)
    {
        if (World.Finished || !TryExecute(command))
        {
            sim.Raise(SimEventType.CommandRejected, command.Seat, command.TargetId, (int)command.Type);
        }
    }

    private bool TryExecute(GameCommand command)
    {
        if (command.Type is CommandType.TakeOver or CommandType.ForceResume)
        {
            return command.Seat == GameCommand.HostSeat && ExecuteHost(command);
        }
        if ((uint)command.Seat >= (uint)World.Players.Length || !World.Players[command.Seat].IsAlive)
        {
            return false;
        }
        Player player = World.Players[command.Seat];
        if (command.Type == CommandType.TogglePause)
        {
            return TogglePause(player);
        }
        if (command.Type == CommandType.Surrender)
        {
            sim.MatchRules.Eliminate(player);
            return true;
        }
        if (World.PausedBy >= 0)
        {
            return false;
        }
        return command.Type switch
        {
            <= CommandType.Dig => ExecuteUnits(command),
            <= CommandType.OrderFromSpaceport => ExecuteProduction(command, player),
            <= CommandType.SetPrimary => ExecuteBuilding(command),
            CommandType.FirePalace => sim.Production.FirePalace(player, command.X, command.Y),
            _ => false,
        };
    }

    private bool ExecuteHost(GameCommand command)
    {
        if (command.Type == CommandType.ForceResume)
        {
            return Resume();
        }
        var level = (Controller)command.Amount;
        if ((uint)command.TargetId >= (uint)World.Players.Length || level is not (Controller.AiEasy or Controller.AiNormal or Controller.AiHard)
            || !World.Players[command.TargetId].IsAlive)
        {
            return false;
        }
        World.Players[command.TargetId].Controller = level;
        sim.Raise(SimEventType.PlayerTakenOver, command.TargetId);
        if (World.PausedBy == command.TargetId)
        {
            Resume();
        }
        return true;
    }

    private bool TogglePause(Player player)
    {
        if (World.PausedBy >= 0)
        {
            // Only the player who paused, or a teammate, may continue. The host can always force it.
            return World.AreAllies(World.PausedBy, player.Seat) && Resume();
        }
        bool alone = World.Players.Count(other => other.Controller == Controller.Human) <= 1;
        if (player.PausesLeft <= 0 && !alone)
        {
            return false;
        }
        if (!alone)
        {
            player.PausesLeft--;
        }
        World.PausedBy = player.Seat;
        sim.Raise(SimEventType.Paused, player.Seat);
        return true;
    }

    private bool Resume()
    {
        if (World.PausedBy < 0)
        {
            return false;
        }
        sim.Raise(SimEventType.Resumed, World.PausedBy);
        World.PausedBy = -1;
        return true;
    }

    // ---- Units

    private bool ExecuteUnits(GameCommand command)
    {
        List<Unit> units = OwnUnits(command);
        if (units.Count == 0 || !World.InBounds(command.X, command.Y))
        {
            return false;
        }
        int cell = World.CellOf(command.X, command.Y);
        switch (command.Type)
        {
            case CommandType.Move:
            case CommandType.AttackMove:
                units.ForEach(Interrupt);
                sim.Movement.OrderGroup(units, cell, command.Type == CommandType.Move ? UnitOrder.Move : UnitOrder.AttackMove);
                return true;
            case CommandType.Stop:
                units.ForEach(Interrupt);
                return true;
            case CommandType.Attack:
                return Attack(command, units);
            case CommandType.Harvest:
                return ForEach(units, unit => unit.Def.IsHarvester, unit => sim.Economy.StartHarvesting(unit, cell));
            case CommandType.ReturnCargo:
                bool validRefinery = command.TargetId == 0
                    || World.FindBuilding(command.TargetId) is { Def.Role: BuildingRole.Refinery } refinery && refinery.Owner == command.Seat;
                return validRefinery && ForEach(units, unit => unit.Def.IsHarvester && unit.Cargo > 0,
                    unit => sim.Economy.StartReturning(unit, command.TargetId));
            case CommandType.Capture:
                if (World.FindBuilding(command.TargetId) is not { } target || World.AreAllies(command.Seat, target.Owner)
                    || target.Def.Role == BuildingRole.Wall || !sim.View(command.Seat).CanSee(target))
                {
                    return false;
                }
                return ForEach(units, unit => unit.Def.CanCapture, unit =>
                {
                    unit.Order = UnitOrder.Capture;
                    unit.OrderTarget = target.Id;
                });
            case CommandType.Repair:
                return Repair(command, units);
            case CommandType.Deploy:
                bool deployed = false;
                foreach (Unit unit in units)
                {
                    if (unit.Def.DeployDef is not null)
                    {
                        Interrupt(unit);
                        deployed |= sim.Production.OrderDeploy(unit);
                    }
                }
                return deployed;
            case CommandType.Dig:
                return Dig(command, units, cell);
            default:
                return false;
        }
    }

    private bool Attack(GameCommand command, List<Unit> units)
    {
        Unit? unitTarget = World.FindUnit(command.TargetId);
        Building? buildingTarget = World.FindBuilding(command.TargetId);
        PlayerView view = sim.View(command.Seat);
        bool visible = unitTarget is not null ? view.CanSee(unitTarget) && unitTarget.Owner != command.Seat
            : buildingTarget is not null && view.CanSee(buildingTarget) && buildingTarget.Owner != command.Seat;
        return visible && ForEach(units, unit => unit.Def.WeaponDef is not null, unit =>
        {
            unit.Order = UnitOrder.Attack;
            unit.OrderTarget = command.TargetId;
        });
    }

    private bool Dig(GameCommand command, List<Unit> units, int from)
    {
        if (sim.Data.Rules.Trenches is null || (uint)command.Amount >= (uint)World.CellCount || !sim.View(command.Seat).IsExplored(from))
        {
            return false;
        }
        bool any = false;
        foreach (Unit unit in units)
        {
            if (unit.Def.CanCapture)
            {
                Interrupt(unit);
                any |= sim.Trenches.Order(unit, from, command.Amount);
            }
        }
        return any;
    }

    private bool Repair(GameCommand command, List<Unit> units)
    {
        Building? pad = command.TargetId == 0 ? NearestPad(units[0]) : World.FindBuilding(command.TargetId);
        if (pad is null || pad.Def.Role != BuildingRole.RepairPad || !World.AreAllies(command.Seat, pad.Owner))
        {
            return false;
        }
        List<Unit> vehicles = [.. units.Where(unit => unit.Def.IsVehicle)];
        vehicles.ForEach(Interrupt);
        sim.Movement.OrderGroup(vehicles, World.CellOf(pad.TileX + pad.Def.Width / 2, pad.TileY + pad.Def.Height / 2), UnitOrder.Move);
        return vehicles.Count > 0;
    }

    private Building? NearestPad(Unit unit) => World.Buildings
        .Where(building => building.Def.Role == BuildingRole.RepairPad && World.AreAllies(unit.Owner, building.Owner))
        .MinBy(building => Geometry.TilesFrom(building, World.CellX(unit.Cell), World.CellY(unit.Cell)));

    private bool ForEach(List<Unit> units, Func<Unit, bool> applies, Action<Unit> order)
    {
        bool any = false;
        foreach (Unit unit in units)
        {
            if (applies(unit))
            {
                Interrupt(unit);
                order(unit);
                any = true;
            }
        }
        return any;
    }

    /// <summary>Clears whatever the unit was doing.</summary>
    private void Interrupt(Unit unit)
    {
        sim.Economy.StopHarvesting(unit);
        MovementSystem.Halt(unit);
        unit.Order = UnitOrder.Idle;
        unit.OrderCell = -1;
        unit.OrderTarget = 0;
        unit.OrderFlow = -1;
        unit.AttackTarget = 0;
        unit.GuardCell = unit.Cell;
    }

    /// <summary>The listed units that the player owns, each once, in id order.</summary>
    private List<Unit> OwnUnits(GameCommand command)
    {
        var units = new List<Unit>();
        int previous = 0;
        foreach (int id in command.UnitIds.Order())
        {
            if (id != previous && World.FindUnit(id) is { IsDead: false, IsCarried: false, PassengerId: 0 } unit && unit.Owner == command.Seat)
            {
                units.Add(unit);
            }
            previous = id;
        }
        return units;
    }

    // ---- Production and buildings

    private bool ExecuteProduction(GameCommand command, Player player)
    {
        bool isUnit = command.Type is CommandType.QueueUnit or CommandType.CancelUnit or CommandType.OrderFromSpaceport;
        int count = isUnit ? sim.Data.Units.Count : sim.Data.Buildings.Count;
        if ((uint)command.TypeIndex >= (uint)count)
        {
            return false;
        }
        if (isUnit)
        {
            UnitDef unit = sim.Data.Units[command.TypeIndex];
            return command.Type switch
            {
                CommandType.QueueUnit => sim.Production.Enqueue(player, unit),
                CommandType.CancelUnit => sim.Production.Cancel(player, unit),
                _ => sim.Production.OrderFromSpaceport(player, unit),
            };
        }
        BuildingDef building = sim.Data.Buildings[command.TypeIndex];
        return command.Type switch
        {
            CommandType.QueueBuilding => sim.Production.Enqueue(player, building),
            CommandType.CancelBuilding => sim.Production.Cancel(player, building),
            _ => sim.Production.Place(player, building, command.X, command.Y),
        };
    }

    private bool ExecuteBuilding(GameCommand command)
    {
        if (World.FindBuilding(command.TargetId) is not { IsDead: false } building || building.Owner != command.Seat)
        {
            return false;
        }
        switch (command.Type)
        {
            case CommandType.SellBuilding:
                return sim.Production.Sell(building);
            case CommandType.ToggleRepair:
                building.Repairing = !building.Repairing && building.Health < building.MaxHealth;
                return true;
            case CommandType.SetRally:
                if (!World.InBounds(command.X, command.Y))
                {
                    return false;
                }
                sim.Production.SetRally(building, World.CellOf(command.X, command.Y));
                return true;
            default:
                sim.Production.MakePrimary(building);
                return true;
        }
    }
}
