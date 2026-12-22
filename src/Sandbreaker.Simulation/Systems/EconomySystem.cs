using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>Harvesters, storage, power, repairs, decay and crystal growth.</summary>
internal sealed class EconomySystem(Simulation sim)
{
    private const int RepairInterval = 10;
    private const int NoFieldRetryTicks = 40;
    private const int QueuePenaltyTiles = 8;

    private World World => sim.World;
    private Rules Rules => sim.Data.Rules;

    public void Update()
    {
        foreach (Unit unit in World.Units)
        {
            if (unit.Def.IsHarvester && !unit.IsDead && !unit.IsCarried)
            {
                UpdateHarvester(unit);
            }
        }
        if (World.Tick % Rules.Crystal.RegrowIntervalTicks == 0)
        {
            Regrow();
        }
        if (World.Tick % Rules.Foundation.DecayIntervalTicks == 0)
        {
            Decay();
        }
        if (World.Tick % RepairInterval == 0)
        {
            Repair();
        }
    }

    // ---- Credits

    /// <summary>Takes credits, harvested ones first. Returns false and takes nothing when there are too few.</summary>
    public static bool Spend(Player player, int amount)
    {
        if (player.Credits < amount)
        {
            return false;
        }
        int fromStore = Math.Min(player.Stored, amount);
        player.Stored -= fromStore;
        player.Cash -= amount - fromStore;
        player.Stats.CreditsSpent += amount;
        return true;
    }

    public static void Refund(Player player, int amount)
    {
        player.Cash += amount;
        player.Stats.CreditsSpent -= amount;
    }

    /// <summary>Recounts buildings, power and storage.</summary>
    public void UpdateTotals()
    {
        foreach (Player player in World.Players)
        {
            Array.Clear(player.BuildingCounts);
            player.PowerProduced = 0;
            player.PowerUsed = 0;
            player.StorageCapacity = Rules.Economy.BaseStorage;
        }
        foreach (Building building in World.Buildings)
        {
            Player owner = World.Players[building.Owner];
            owner.BuildingCounts[building.TypeIndex]++;
            owner.PowerProduced += building.Def.PowerProduced;
            owner.PowerUsed += building.Def.PowerUsed;
            owner.StorageCapacity += building.Def.Storage;
        }
        foreach (Player player in World.Players)
        {
            player.Stored = Math.Min(player.Stored, player.StorageCapacity);
            if (player.LowPower && !player.WasLowPower && player.IsAlive)
            {
                sim.Raise(SimEventType.LowPower, player.Seat);
            }
            player.WasLowPower = player.LowPower;
        }
    }

    // ---- Harvesters

    public void StartHarvesting(Unit unit, int nearCell)
    {
        unit.Order = UnitOrder.Harvest;
        unit.HarvestCell = FindField(unit, nearCell);
        unit.HarvestPhase = unit.Cargo >= unit.Def.CargoCapacity ? HarvestPhase.ToRefinery : HarvestPhase.ToField;
        LeaveDock(unit);
        unit.DockId = 0;
        MovementSystem.Halt(unit);
    }

    /// <summary>
    /// Sends a new harvester to the crystal closest to its refinery. Buildings let units out at the bottom,
    /// so the crystal closest to the harvester would depend on which way the base lies.
    /// </summary>
    public void StartHarvestingNearHome(Unit unit) =>
        StartHarvesting(unit, BestRefinery(unit) is { } refinery ? CenterOf(refinery) : unit.Cell);

    private int CenterOf(Building building) =>
        World.CellOf(building.TileX + building.Def.Width / 2, building.TileY + building.Def.Height / 2);

    public void StartReturning(Unit unit, int refineryId)
    {
        LeaveDock(unit);
        unit.Order = UnitOrder.Harvest;
        unit.HarvestPhase = HarvestPhase.ToRefinery;
        unit.DockId = refineryId;
        MovementSystem.Halt(unit);
    }

    public void StopHarvesting(Unit unit)
    {
        LeaveDock(unit);
        unit.HarvestPhase = HarvestPhase.None;
        unit.DockId = 0;
    }

    private void LeaveDock(Unit unit)
    {
        if (World.FindBuilding(unit.DockId) is { } refinery && refinery.DockedUnit == unit.Id)
        {
            refinery.DockedUnit = 0;
        }
    }

    private void UpdateHarvester(Unit unit)
    {
        switch (unit.HarvestPhase)
        {
            case HarvestPhase.ToField:
                GoToField(unit);
                break;
            case HarvestPhase.Harvesting:
                Harvest(unit);
                break;
            case HarvestPhase.ToRefinery:
                GoToRefinery(unit);
                break;
            case HarvestPhase.Unloading:
                Unload(unit);
                break;
        }
    }

    private void GoToField(Unit unit)
    {
        if (unit.NextCell < 0 && unit.Cell == unit.HarvestCell && World.Crystal[unit.Cell] > 0)
        {
            MovementSystem.Halt(unit);
            unit.HarvestPhase = HarvestPhase.Harvesting;
            return;
        }
        if (unit.HarvestCell >= 0)
        {
            Unit? other = sim.Movement.VehicleAt(unit.HarvestCell);
            bool taken = other is not null && other != unit && other.NextCell < 0
                && sim.Movement.Paths.CellDistanceSquared(unit.Cell, unit.HarvestCell) <= 9;
            if (World.Crystal[unit.HarvestCell] > 0 && !taken)
            {
                if (unit.GoalCell != unit.HarvestCell)
                {
                    sim.Movement.SetGoal(unit, unit.HarvestCell);
                    if (unit.GoalCell != unit.HarvestCell)
                    {
                        unit.HarvestCell = -1;
                    }
                }
                return;
            }
        }
        if ((World.Tick + unit.Id) % (unit.HarvestCell >= 0 ? 4 : NoFieldRetryTicks) != 0)
        {
            return;
        }
        int found = FindField(unit, unit.HarvestCell >= 0 ? unit.HarvestCell : unit.Cell);
        unit.HarvestCell = found;
        if (found < 0 && unit.Cargo > 0)
        {
            unit.HarvestPhase = HarvestPhase.ToRefinery;
            MovementSystem.Halt(unit);
        }
    }

    private void Harvest(Unit unit)
    {
        int amount = Math.Min(Rules.Economy.HarvestPerTick, Math.Min(World.Crystal[unit.Cell], unit.Def.CargoCapacity - unit.Cargo));
        World.Crystal[unit.Cell] -= amount;
        unit.Cargo += amount;
        if (unit.Cargo >= unit.Def.CargoCapacity)
        {
            unit.HarvestPhase = HarvestPhase.ToRefinery;
            unit.DockId = 0;
        }
        else if (World.Crystal[unit.Cell] == 0)
        {
            unit.HarvestCell = FindField(unit, unit.Cell);
            unit.HarvestPhase = unit.HarvestCell < 0 ? HarvestPhase.ToRefinery : HarvestPhase.ToField;
        }
    }

    private void GoToRefinery(Unit unit)
    {
        Building? refinery = World.FindBuilding(unit.DockId);
        if (refinery is null || refinery.IsDead || refinery.Owner != unit.Owner)
        {
            refinery = BestRefinery(unit);
            unit.DockId = refinery?.Id ?? 0;
            MovementSystem.Halt(unit);
            if (refinery is null)
            {
                return;
            }
        }
        if (unit.NextCell < 0 && Geometry.TilesFrom(refinery, World.CellX(unit.Cell), World.CellY(unit.Cell)) <= 1)
        {
            MovementSystem.Halt(unit);
            Unit? docked = World.FindUnit(refinery.DockedUnit);
            if (docked is null || docked.DockId != refinery.Id || docked.HarvestPhase != HarvestPhase.Unloading)
            {
                refinery.DockedUnit = unit.Id;
                unit.HarvestPhase = HarvestPhase.Unloading;
            }
            return;
        }
        if (unit.GoalCell < 0 && (World.Tick + unit.Id) % 8 == 0)
        {
            int cell = DockFor(unit, refinery);
            if (cell >= 0)
            {
                sim.Movement.SetGoal(unit, cell);
            }
        }
    }

    /// <summary>
    /// The free tile beside the refinery that is closest to the harvester. Every side counts the same, or
    /// bases with their crystal on the wrong side would earn less.
    /// </summary>
    private int DockFor(Unit unit, Building refinery)
    {
        int best = -1;
        long bestDistance = long.MaxValue;
        for (int y = refinery.TileY - 1; y <= refinery.TileY + refinery.Def.Height; y++)
        {
            for (int x = refinery.TileX - 1; x <= refinery.TileX + refinery.Def.Width; x++)
            {
                if (!World.InBounds(x, y) || !sim.Movement.IsFree(unit.Def, World.CellOf(x, y), unit.Cell))
                {
                    continue;
                }
                long distance = sim.Movement.Paths.CellDistanceSquared(World.CellOf(x, y), unit.Cell);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = World.CellOf(x, y);
                }
            }
        }
        return best >= 0 ? best
            : sim.Movement.FindFreeCell(unit.Def, CenterOf(refinery), 6, unit.Cell);
    }

    private void Unload(Unit unit)
    {
        Building? refinery = World.FindBuilding(unit.DockId);
        if (refinery is null || refinery.IsDead || refinery.Owner != unit.Owner)
        {
            unit.HarvestPhase = HarvestPhase.ToRefinery;
            unit.DockId = 0;
            return;
        }
        Player player = World.Players[unit.Owner];
        int amount = Math.Min(Rules.Economy.UnloadPerTick, unit.Cargo);
        int room = player.StorageCapacity - player.Stored;
        if (room < amount)
        {
            // A full store makes the harvester wait. Nothing is lost, but income stops.
            amount = Math.Max(0, room);
            if (World.Tick % 200 == 0)
            {
                sim.Raise(SimEventType.StorageFull, player.Seat, unit.Id, 0, unit.X, unit.Y);
            }
        }
        unit.Cargo -= amount;
        player.Stored += amount;
        player.Stats.CreditsHarvested += amount;
        if (unit.Cargo == 0)
        {
            LeaveDock(unit);
            unit.DockId = 0;
            unit.HarvestPhase = HarvestPhase.ToField;
        }
    }

    private Building? BestRefinery(Unit unit)
    {
        Building? best = null;
        long bestScore = long.MaxValue;
        foreach (Building building in World.Buildings)
        {
            if (building.Owner != unit.Owner || building.Def.Role != BuildingRole.Refinery || building.IsDead)
            {
                continue;
            }
            long score = Geometry.TilesFrom(building, World.CellX(unit.Cell), World.CellY(unit.Cell));
            foreach (Unit other in World.Units)
            {
                if (other != unit && other.DockId == building.Id && other.HarvestPhase >= HarvestPhase.ToRefinery)
                {
                    score += QueuePenaltyTiles;
                }
            }
            if (score < bestScore)
            {
                bestScore = score;
                best = building;
            }
        }
        return best;
    }

    /// <summary>The nearest tile with crystal that no other harvester is using, or -1.</summary>
    private int FindField(Unit unit, int near)
    {
        var claimed = new List<int>();
        foreach (Unit other in World.Units)
        {
            if (other != unit && other.Def.IsHarvester && other.HarvestPhase is HarvestPhase.ToField or HarvestPhase.Harvesting)
            {
                claimed.Add(other.HarvestCell);
            }
        }
        int limit = Math.Max(World.Width, World.Height);
        for (int radius = 0; radius < limit; radius++)
        {
            int best = -1;
            long bestDistance = long.MaxValue;
            foreach (int cell in sim.Movement.Paths.Ring(near, radius))
            {
                if (World.Crystal[cell] <= 0 || claimed.Contains(cell)
                    || !sim.Movement.Paths.AreConnected(1, unit.Cell, cell))
                {
                    continue;
                }
                Unit? vehicle = sim.Movement.VehicleAt(cell);
                if (vehicle is not null && vehicle != unit && vehicle.NextCell < 0)
                {
                    continue;
                }
                long distance = sim.Movement.Paths.CellDistanceSquared(cell, near) * 1024
                    + sim.Movement.Paths.CellDistanceSquared(cell, unit.Cell);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = cell;
                }
            }
            if (best >= 0)
            {
                return best;
            }
        }
        return -1;
    }

    // ---- Slow processes

    private void Regrow()
    {
        int amount = Rules.Crystal.RegrowAmount;
        for (int cell = 0; cell < World.CellCount; cell++)
        {
            if (World.Crystal[cell] < World.CrystalMax[cell])
            {
                World.Crystal[cell] = Math.Min(World.CrystalMax[cell], World.Crystal[cell] + amount);
            }
        }
    }

    private void Decay()
    {
        foreach (Building building in World.Buildings)
        {
            if (building.UnsupportedTiles == 0 || building.IsDead)
            {
                continue;
            }
            int floor = WorldMath.Percent(building.MaxHealth, Rules.Foundation.MinHealthPercent);
            if (building.Health > floor)
            {
                int tiles = building.Def.Width * building.Def.Height;
                int loss = Math.Max(1, (int)((long)building.MaxHealth * Rules.Foundation.DecayPermille * building.UnsupportedTiles / (1000L * tiles)));
                building.Health = Math.Max(floor, building.Health - loss);
            }
        }
    }

    private void Repair()
    {
        foreach (Building building in World.Buildings)
        {
            if (building.Repairing && !building.IsDead)
            {
                building.Repairing = Heal(World.Players[building.Owner], ref building.Health, building.MaxHealth, building.Def.Cost);
            }
        }
        foreach (Unit unit in World.Units)
        {
            if (!unit.Def.IsVehicle || unit.IsDead || unit.IsCarried || unit.NextCell >= 0 || unit.Health >= unit.MaxHealth
                || World.FindBuilding(World.BuildingAt[unit.Cell]) is not { } pad || pad.IsDead
                || pad.Def.Role != BuildingRole.RepairPad || !World.AreAllies(pad.Owner, unit.Owner)
                || World.Players[pad.Owner].LowPower)
            {
                continue;
            }
            Heal(World.Players[unit.Owner], ref unit.Health, unit.MaxHealth, unit.Def.Cost);
        }
    }

    /// <summary>Repairs for one interval. Returns false when there is nothing left to do.</summary>
    private bool Heal(Player player, ref int health, int maxHealth, int cost)
    {
        if (health >= maxHealth)
        {
            return false;
        }
        int permille = Rules.Construction.RepairPermillePerTick * RepairInterval;
        int price = Math.Max(1, (int)((long)cost * Rules.Construction.RepairCostPercent * permille / 100_000));
        if (Spend(player, price))
        {
            health = Math.Min(maxHealth, health + Math.Max(1, (int)((long)maxHealth * permille / 1000)));
        }
        return health < maxHealth;
    }
}
