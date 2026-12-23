using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>Tech tree, build queues, placement, the spaceport and palace charging.</summary>
internal sealed class ProductionSystem(Simulation sim)
{
    private const int ProgressPerTick = 100;
    private const int DeployPatienceTicks = 120;
    private World World => sim.World;
    private Rules Rules => sim.Data.Rules;

    // ---- Questions

    private static bool OwnsAll(Player player, IReadOnlyList<BuildingDef> required)
    {
        foreach (BuildingDef def in required)
        {
            if (player.BuildingCounts[def.Index] == 0)
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsAllowed(List<int> allowed, int index) => allowed.Count == 0 || allowed.Contains(index);

    public bool IsUnlocked(Player player, UnitDef unit) =>
        unit.ProducerDef is not null && player.BuildingCounts[unit.ProducerDef.Index] > 0 && unit.IsFor(player.Faction)
        && OwnsAll(player, unit.RequiresDefs) && IsAllowed(player.AllowedUnits, unit.Index);

    public bool IsUnlocked(Player player, BuildingDef building) =>
        building.IsBuildable && Hub() is { } hub && player.BuildingCounts[hub.Index] > 0
        && building.IsFor(player.Faction) && OwnsAll(player, building.RequiresDefs) && IsAllowed(player.AllowedBuildings, building.Index);

    private BuildingDef? Hub()
    {
        foreach (BuildingDef def in sim.Data.Buildings)
        {
            if (def.Role == BuildingRole.FabricationHub)
            {
                return def;
            }
        }
        return null;
    }

    public int CostOf(Player player, UnitDef unit) => Math.Max(1, WorldMath.Percent(unit.Cost, player.Faction.CostPercent));

    public int SpaceportPrice(Player player, UnitDef unit) =>
        Math.Max(1, WorldMath.Percent(CostOf(player, unit), World.SpaceportPrices[unit.Index]));

    private int SpeedPercent(Player player, BuildingDef producer)
    {
        int factories = Math.Max(1, player.BuildingCounts[producer.Index]);
        int percent = 100 + (factories - 1) * Rules.Construction.ExtraFactorySpeedPercent;
        return player.LowPower ? WorldMath.Percent(percent, Rules.Power.LowPowerProductionPercent) : percent;
    }

    private static int BaseTicks(Player player, UnitDef unit) =>
        Math.Max(1, WorldMath.Percent(unit.BuildTicks, player.Faction.BuildTimePercent));

    public int BuildTicksOf(Player player, UnitDef unit) =>
        unit.ProducerDef is null ? 0 : BaseTicks(player, unit) * 100 / Math.Max(1, SpeedPercent(player, unit.ProducerDef));

    public int BuildTicksOf(Player player, BuildingDef building) =>
        Math.Max(1, building.BuildTicks) * 100 / Math.Max(1, SpeedPercent(player, Hub()!));

    private bool IsBuildingQueue(ProductionQueue queue) =>
        sim.Data.Buildings[queue.ProducerIndex].Role == BuildingRole.FabricationHub;

    private (int Cost, int Work) FirstItem(Player player, ProductionQueue queue)
    {
        if (IsBuildingQueue(queue))
        {
            BuildingDef building = sim.Data.Buildings[queue.Items[0]];
            return (building.Cost, Math.Max(1, building.BuildTicks) * ProgressPerTick);
        }
        UnitDef unit = sim.Data.Units[queue.Items[0]];
        return (CostOf(player, unit), BaseTicks(player, unit) * ProgressPerTick);
    }

    public int QueuePermille(Player player, ProductionQueue queue)
    {
        if (queue.Items.Count == 0)
        {
            return 0;
        }
        return queue.Ready ? 1000 : (int)(queue.Progress * 1000L / FirstItem(player, queue).Work);
    }

    // ---- Queues

    private ProductionQueue? QueueFor(Player player, BuildingDef producer)
    {
        foreach (ProductionQueue queue in player.Queues)
        {
            if (queue.ProducerIndex == producer.Index)
            {
                return queue;
            }
        }
        return null;
    }

    public bool Enqueue(Player player, UnitDef unit) =>
        IsUnlocked(player, unit) && Add(player, unit.ProducerDef!, unit.Index);

    public bool Enqueue(Player player, BuildingDef building) =>
        IsUnlocked(player, building) && Add(player, Hub()!, building.Index);

    /// <summary>
    /// Each building of the type adds its own places. When one is lost the queue keeps what it holds,
    /// but takes nothing new until it is below the lower limit.
    /// </summary>
    public int QueueLimitOf(Player player, BuildingDef producer) =>
        Math.Max(1, player.BuildingCounts[producer.Index]) * Rules.Construction.QueueLimit;

    private bool Add(Player player, BuildingDef producer, int index)
    {
        ProductionQueue? queue = QueueFor(player, producer);
        if (queue is null || queue.Items.Count >= QueueLimitOf(player, producer))
        {
            return false;
        }
        queue.Items.Add(index);
        return true;
    }

    public bool Cancel(Player player, UnitDef unit) =>
        unit.ProducerDef is not null && Remove(player, QueueFor(player, unit.ProducerDef), unit.Index);

    public bool Cancel(Player player, BuildingDef building) =>
        Hub() is { } hub && Remove(player, QueueFor(player, hub), building.Index);

    private bool Remove(Player player, ProductionQueue? queue, int index)
    {
        int position = queue?.Items.LastIndexOf(index) ?? -1;
        if (position < 0)
        {
            return false;
        }
        if (position == 0)
        {
            EconomySystem.Refund(player, WorldMath.Percent(queue!.Paid, Rules.Economy.CancelRefundPercent));
            Reset(queue);
        }
        queue!.Items.RemoveAt(position);
        return true;
    }

    private static void Reset(ProductionQueue queue)
    {
        queue.Progress = 0;
        queue.Paid = 0;
        queue.Ready = false;
        queue.Starved = false;
    }

    public void Update()
    {
        foreach (Player player in World.Players)
        {
            if (!player.IsAlive)
            {
                continue;
            }
            foreach (ProductionQueue queue in player.Queues)
            {
                Advance(player, queue);
            }
            Deliver(player);
            ChargePalace(player);
        }
        UpdateDeploying();
        if (World.Tick % Rules.Spaceport.PriceChangeTicks == 0)
        {
            RollSpaceportPrices();
        }
    }

    private void Advance(Player player, ProductionQueue queue)
    {
        if (queue.Items.Count == 0)
        {
            return;
        }
        BuildingDef producer = sim.Data.Buildings[queue.ProducerIndex];
        if (player.BuildingCounts[queue.ProducerIndex] == 0)
        {
            EconomySystem.Refund(player, queue.Paid);
            Reset(queue);
            queue.Items.Clear();
            return;
        }
        if (!queue.Ready)
        {
            (int cost, int work) = FirstItem(player, queue);
            int progress = Math.Min(work, queue.Progress + SpeedPercent(player, producer) * ProgressPerTick / 100);
            int due = (int)((long)cost * progress / work) - queue.Paid;
            if (due > 0 && !EconomySystem.Spend(player, due))
            {
                if (!queue.Starved)
                {
                    queue.Starved = true;
                    sim.Raise(SimEventType.InsufficientCredits, player.Seat);
                }
                return;
            }
            queue.Starved = false;
            queue.Paid += Math.Max(0, due);
            queue.Progress = progress;
            if (progress < work)
            {
                return;
            }
            queue.Ready = true;
            if (IsBuildingQueue(queue))
            {
                sim.Raise(SimEventType.BuildingReady, player.Seat, 0, queue.Items[0]);
            }
        }
        if (!IsBuildingQueue(queue))
        {
            ReleaseUnit(player, queue, producer);
        }
    }

    private void ReleaseUnit(Player player, ProductionQueue queue, BuildingDef producer)
    {
        Building? factory = PrimaryOf(player.Seat, producer);
        UnitDef def = sim.Data.Units[queue.Items[0]];
        Unit? unit = factory is null ? null : SpawnAt(player.Seat, def, factory);
        if (unit is null)
        {
            if (World.Tick % 100 == 0)
            {
                sim.Raise(SimEventType.NoExit, player.Seat, factory?.Id ?? 0);
            }
            return;
        }
        Reset(queue);
        queue.Items.RemoveAt(0);
        player.Stats.UnitsBuilt++;
        sim.Raise(SimEventType.UnitReady, player.Seat, unit.Id, def.Index, unit.X, unit.Y);
    }

    private Building? PrimaryOf(int seat, BuildingDef def)
    {
        Building? first = null;
        foreach (Building building in World.Buildings)
        {
            if (building.Owner == seat && building.TypeIndex == def.Index && !building.IsDead)
            {
                if (building.Primary)
                {
                    return building;
                }
                first ??= building;
            }
        }
        return first;
    }

    /// <summary>Lets a unit out below a building and sends it to the rally point or to work.</summary>
    public Unit? SpawnAt(int seat, UnitDef def, Building building, int maxRadius = 6)
    {
        int exit = World.CellOf(building.TileX + building.Def.Width / 2,
            Math.Min(World.Height - 1, building.TileY + building.Def.Height));
        Unit? unit = sim.SpawnUnit(seat, def, exit, maxRadius);
        if (unit is null)
        {
            return null;
        }
        if (def.IsHarvester)
        {
            sim.Economy.StartHarvestingNearHome(unit);
        }
        else if (building.RallyCell >= 0)
        {
            sim.Movement.OrderGroup([unit], building.RallyCell, UnitOrder.Move);
        }
        return unit;
    }

    // ---- Placement

    public bool CanPlace(int seat, BuildingDef def, int tileX, int tileY)
    {
        if (tileX < 0 || tileY < 0 || tileX + def.Width > World.Width || tileY + def.Height > World.Height)
        {
            return false;
        }
        bool isFoundation = def.Role == BuildingRole.Foundation;
        int free = 0;
        for (int y = tileY; y < tileY + def.Height; y++)
        {
            for (int x = tileX; x < tileX + def.Width; x++)
            {
                int cell = World.CellOf(x, y);
                bool open = World.Terrain[cell] == Terrain.Rock && World.BuildingAt[cell] == 0
                    && World.Players[seat].Vision[cell] != Player.Unexplored
                    && (isFoundation ? World.Foundation[cell] == 0 : !sim.Movement.HasGroundUnit(cell));
                if (open)
                {
                    free++;
                }
                else if (!isFoundation)
                {
                    return false;
                }
            }
        }
        return free > 0 && IsNearBase(seat, def, tileX, tileY);
    }

    private bool IsNearBase(int seat, BuildingDef def, int tileX, int tileY)
    {
        int radius = def.Role == BuildingRole.Foundation
            ? Rules.Construction.FoundationRadiusTiles
            : Rules.Construction.BuildRadiusTiles;
        foreach (Building building in World.Buildings)
        {
            if (building.Owner != seat || !building.Def.CountsForSurvival || building.IsDead)
            {
                continue;
            }
            int gapX = Math.Max(building.TileX - (tileX + def.Width), tileX - (building.TileX + building.Def.Width));
            int gapY = Math.Max(building.TileY - (tileY + def.Height), tileY - (building.TileY + building.Def.Height));
            if (Math.Max(gapX, gapY) < radius)
            {
                return true;
            }
        }
        return false;
    }

    public bool Place(Player player, BuildingDef def, int tileX, int tileY)
    {
        ProductionQueue? queue = Hub() is { } hub ? QueueFor(player, hub) : null;
        if (queue is not { Ready: true } || queue.Items[0] != def.Index || !CanPlace(player.Seat, def, tileX, tileY))
        {
            return false;
        }
        Reset(queue);
        queue.Items.RemoveAt(0);
        int x = (tileX * 2 + def.Width) * WorldMath.HalfTile, y = (tileY * 2 + def.Height) * WorldMath.HalfTile;
        if (def.Role == BuildingRole.Foundation)
        {
            for (int cellY = tileY; cellY < tileY + def.Height; cellY++)
            {
                for (int cellX = tileX; cellX < tileX + def.Width; cellX++)
                {
                    int cell = World.CellOf(cellX, cellY);
                    if (World.Terrain[cell] == Terrain.Rock && World.BuildingAt[cell] == 0)
                    {
                        World.Foundation[cell] = 1;
                        World.Trench[cell] = 0;
                    }
                }
            }
            sim.Raise(SimEventType.BuildingPlaced, player.Seat, 0, def.Index, x, y);
            return true;
        }
        Building building = sim.SpawnBuilding(player.Seat, def, tileX, tileY, withFoundation: false);
        player.Stats.BuildingsBuilt++;
        // Counted at once, so the next command in the same step sees it.
        player.BuildingCounts[def.Index]++;
        sim.Raise(SimEventType.BuildingPlaced, player.Seat, building.Id, def.Index, x, y);
        if (def.GrantsUnitDef is not null)
        {
            SpawnAt(player.Seat, def.GrantsUnitDef, building);
        }
        return true;
    }

    /// <summary>Starts unfolding. Own units in the way get some time to leave first.</summary>
    public bool OrderDeploy(Unit unit)
    {
        if (!HasRoomToDeploy(unit))
        {
            return false;
        }
        unit.Order = UnitOrder.Deploy;
        unit.OrderTarget = World.Tick + DeployPatienceTicks;
        TryDeploy(unit);
        return true;
    }

    private void UpdateDeploying()
    {
        // Deploying adds a building, never a unit, so the list is safe to walk.
        foreach (Unit unit in World.Units)
        {
            if (unit.Order == UnitOrder.Deploy && !unit.IsDead && unit.NextCell < 0 && (World.Tick + unit.Id) % 4 == 0)
            {
                if (World.Tick > unit.OrderTarget || !HasRoomToDeploy(unit))
                {
                    unit.Order = UnitOrder.Idle;
                    unit.OrderTarget = 0;
                    sim.Raise(SimEventType.CommandRejected, unit.Owner, unit.Id, (int)Commands.CommandType.Deploy, unit.X, unit.Y);
                    continue;
                }
                TryDeploy(unit);
            }
        }
    }

    private bool HasRoomToDeploy(Unit unit)
    {
        BuildingDef? def = unit.Def.DeployDef;
        if (def is null || unit.IsCarried)
        {
            return false;
        }
        int cell = unit.NextCell >= 0 ? unit.NextCell : unit.Cell;
        int tileX = World.CellX(cell) - def.Width / 2, tileY = World.CellY(cell) - def.Height / 2;
        for (int y = tileY; y < tileY + def.Height; y++)
        {
            for (int x = tileX; x < tileX + def.Width; x++)
            {
                if (!World.InBounds(x, y) || World.Terrain[World.CellOf(x, y)] != Terrain.Rock || World.BuildingAt[World.CellOf(x, y)] != 0)
                {
                    return false;
                }
            }
        }
        return true;
    }

    private void TryDeploy(Unit unit)
    {
        if (unit.NextCell >= 0)
        {
            return;
        }
        BuildingDef def = unit.Def.DeployDef!;
        int tileX = World.CellX(unit.Cell) - def.Width / 2, tileY = World.CellY(unit.Cell) - def.Height / 2;
        sim.Movement.Release(unit);
        for (int y = tileY; y < tileY + def.Height; y++)
        {
            for (int x = tileX; x < tileX + def.Width; x++)
            {
                if (sim.Movement.HasGroundUnit(World.CellOf(x, y)))
                {
                    sim.Movement.PlaceAt(unit, unit.Cell);
                    sim.Movement.ClearArea(unit.Owner, tileX, tileY, def.Width, def.Height, unit);
                    return;
                }
            }
        }
        int health = unit.Health;
        Simulation.Consume(unit);
        // The crawler carries its own foundation.
        Building building = sim.SpawnBuilding(unit.Owner, def, tileX, tileY, withFoundation: true);
        building.Health = Math.Max(1, (int)((long)building.MaxHealth * health / unit.MaxHealth));
        World.Players[unit.Owner].BuildingCounts[def.Index]++;
        sim.Raise(SimEventType.BuildingPlaced, unit.Owner, building.Id, def.Index, building.CenterX, building.CenterY);
    }

    // ---- Spaceport and palace

    public void RollSpaceportPrices()
    {
        for (int i = 0; i < World.SpaceportPrices.Length; i++)
        {
            World.SpaceportPrices[i] = World.Random.Range(Rules.Spaceport.MinPricePercent, Rules.Spaceport.MaxPricePercent);
        }
    }

    private Building? FirstOf(int seat, BuildingRole role)
    {
        Building? first = null;
        foreach (Building building in World.Buildings)
        {
            if (building.Owner == seat && building.Def.Role == role && !building.IsDead)
            {
                if (building.Primary)
                {
                    return building;
                }
                first ??= building;
            }
        }
        return first;
    }

    public bool OrderFromSpaceport(Player player, UnitDef unit)
    {
        if (!unit.SpaceportStock || !unit.IsFor(player.Faction) || !IsAllowed(player.AllowedUnits, unit.Index)
            || FirstOf(player.Seat, BuildingRole.Spaceport) is not { } spaceport || !IsAllowed(player.AllowedBuildings, spaceport.TypeIndex)
            || player.Deliveries.Count >= Rules.Construction.QueueLimit || !EconomySystem.Spend(player, SpaceportPrice(player, unit)))
        {
            return false;
        }
        player.Deliveries.Add(new Delivery { UnitType = unit.Index, ArrivalTick = World.Tick + Rules.Spaceport.DeliveryTicks });
        return true;
    }

    private void Deliver(Player player)
    {
        while (player.Deliveries.Count > 0 && player.Deliveries[0].ArrivalTick <= World.Tick)
        {
            UnitDef def = sim.Data.Units[player.Deliveries[0].UnitType];
            Building? port = FirstOf(player.Seat, BuildingRole.Spaceport);
            if (port is null)
            {
                EconomySystem.Refund(player, CostOf(player, def));
            }
            else
            {
                Unit? unit = SpawnAt(player.Seat, def, port);
                if (unit is null)
                {
                    return;
                }
                player.Stats.UnitsBuilt++;
                sim.Raise(SimEventType.DeliveryArrived, player.Seat, unit.Id, def.Index, unit.X, unit.Y);
            }
            player.Deliveries.RemoveAt(0);
        }
    }

    private void ChargePalace(Player player)
    {
        int needed = player.Faction.PalacePower.ChargeTicks;
        if (player.LowPower || player.PalaceCharge >= needed || FirstOf(player.Seat, BuildingRole.Palace) is not { } palace)
        {
            return;
        }
        if (++player.PalaceCharge == needed)
        {
            sim.Raise(SimEventType.PalaceReady, player.Seat, palace.Id, palace.TypeIndex, palace.CenterX, palace.CenterY);
        }
    }

    public bool FirePalace(Player player, int x, int y)
    {
        PalacePower power = player.Faction.PalacePower;
        if (player.PalaceCharge < power.ChargeTicks || FirstOf(player.Seat, BuildingRole.Palace) is not { } palace)
        {
            return false;
        }
        if (power.Type == PalacePowerType.Missile)
        {
            if (!World.InBounds(x, y) || power.WeaponDef is null)
            {
                return false;
            }
            sim.Combat.LaunchMissile(player.Seat, palace, power.WeaponDef, x, y);
        }
        else
        {
            for (int i = 0; i < power.Count; i++)
            {
                SpawnAt(player.Seat, power.UnitDef!, palace);
            }
            sim.Raise(SimEventType.UnitReady, player.Seat, 0, power.UnitDef!.Index, palace.CenterX, palace.CenterY);
        }
        player.PalaceCharge = 0;
        return true;
    }

    // ---- Selling and capturing

    public int SellRefund(Building building) =>
        (int)((long)WorldMath.Percent(building.Def.Cost, Rules.Economy.SellRefundPercent) * building.Health / building.MaxHealth);

    public bool Sell(Building building)
    {
        EconomySystem.Refund(World.Players[building.Owner], SellRefund(building));
        building.Health = 0;
        sim.Raise(SimEventType.BuildingSold, building.Owner, building.Id, building.TypeIndex, building.CenterX, building.CenterY);
        return true;
    }

    public void Capture(Building building, int seat)
    {
        building.Owner = seat;
        building.Repairing = false;
        building.RallyCell = RallyOf(seat, building.TypeIndex, building);
        building.DockedUnit = 0;
        building.AttackTarget = 0;
        building.Primary = !World.Buildings.Any(other => other != building && other.Owner == seat && other.TypeIndex == building.TypeIndex && other.Primary);
        sim.Raise(SimEventType.BuildingCaptured, seat, building.Id, building.TypeIndex, building.CenterX, building.CenterY);
    }

    /// <summary>
    /// Units come out of the primary building, whichever one the player has selected. So all buildings
    /// of a kind share the rally point, and it stays when the primary one changes or is lost.
    /// </summary>
    public void SetRally(Building building, int cell)
    {
        foreach (Building other in World.Buildings)
        {
            if (other.Owner == building.Owner && other.TypeIndex == building.TypeIndex)
            {
                other.RallyCell = cell;
            }
        }
    }

    /// <summary>The rally point of the player's buildings of a kind, or -1.</summary>
    public int RallyOf(int seat, int typeIndex, Building? except = null) =>
        World.Buildings.FirstOrDefault(other =>
            other != except && other.Owner == seat && other.TypeIndex == typeIndex && !other.IsDead)?.RallyCell ?? -1;

    public void MakePrimary(Building building)
    {
        foreach (Building other in World.Buildings)
        {
            if (other.Owner == building.Owner && other.TypeIndex == building.TypeIndex)
            {
                other.Primary = other == building;
            }
        }
    }
}
