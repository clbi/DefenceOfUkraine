using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>Unfolds, builds, repairs and rebuilds the base, and fires the palace.</summary>
internal sealed class BaseBuilder(Situation situation, Orders orders)
{
    private const int BlockedTicks = 600;
    private const int MaxSilos = 4;
    /// <summary>A bankrupt opponent sells buildings while it has less than this for soldiers.</summary>
    private const int LastStandCredits = 120;
    /// <summary>Ticks to wait for units that stand in the way of the hub.</summary>
    private const int DeployPatience = 200;

    private readonly SitePlanner _sites = new(situation);

    /// <summary>With a single harvester one bite of the Maw ends the income, so everything goes to the next one.</summary>
    private readonly bool _isFragile = situation.Rules.Settings.MissionId.Length == 0 && situation.Harvesters.Count < 2;

    private static bool IsBasic(BuildingDef def) => def.Role is BuildingRole.Power or BuildingRole.Refinery or BuildingRole.Factory;

    /// <summary>Returns the credits to save for the next building.</summary>
    public int Run()
    {
        RepairBuildings();
        FirePalace();
        BuildingDef hub = situation.Data.Buildings.First(def => def.Role == BuildingRole.FabricationHub);
        if (situation.CountOf(hub) == 0)
        {
            Deploy(hub);
            return 0;
        }
        ProductionQueue queue = situation.Rules.QueueOf(situation.Seat, hub);
        return RescueEconomy(queue) ?? Build(queue);
    }

    /// <summary>
    /// Without harvesters there is no income, and everything started competes for the last credits.
    /// Drops it all for one harvester, or a refinery that comes with one, and sells what it takes.
    /// Returns the credits to save, or null when there is no emergency.
    /// </summary>
    private int? RescueEconomy(ProductionQueue queue)
    {
        if (situation.Rules.Settings.MissionId.Length > 0)
        {
            // Missions decide themselves what the enemy has. A base without income may be meant that way.
            return null;
        }
        BuildingDef refinery = situation.Data.Buildings.First(def => def.Role == BuildingRole.Refinery);
        UnitDef harvester = situation.Data.Units.First(def => def.IsHarvester);
        if (situation.World.Units.Any(unit => unit.TrueOwner == situation.Seat && unit.Def.IsHarvester)
            || !refinery.RequiresDefs.All(required => situation.CountOf(required) > 0))
        {
            situation.Memory.BankruptTick = -1;
            return null;
        }
        bool viaFactory = situation.CountOf(refinery) > 0 && situation.CanBuild(harvester);
        if (!viaFactory && !IsPossible(refinery))
        {
            return null;
        }

        int price = viaFactory ? situation.Rules.CostOf(situation.Seat, harvester) : refinery.Cost;
        int missing = price - situation.Player.Credits - situation.Player.Queues.Sum(other => other.Items.Count > 0 && !other.Ready ? other.Paid : 0);
        List<Building> sellable = [.. SellOrder(viaFactory ? harvester.ProducerDef : null)];
        if (missing > sellable.Sum(RefundOf))
        {
            FightToTheEnd(queue);
            return 0;
        }
        situation.Memory.BankruptTick = -1;
        if (price > situation.Player.Credits)
        {
            DropAllBut(viaFactory ? harvester : refinery, queue);
        }
        if (missing > 0)
        {
            orders.Use(CommandType.SellBuilding, sellable[0]);
        }
        if (!viaFactory || queue.Ready)
        {
            Build(queue, viaFactory ? null : refinery);
        }
        return price;
    }

    private void DropAllBut(Definition? wanted, ProductionQueue buildingQueue)
    {
        foreach (ProductionQueue queue in situation.Player.Queues)
        {
            bool isBuildings = queue == buildingQueue;
            for (int i = queue.Items.Count - 1; i >= 0; i--)
            {
                Definition item = isBuildings ? situation.Data.Buildings[queue.Items[i]] : situation.Data.Units[queue.Items[i]];
                bool isFinished = i == 0 && queue.Ready;
                if (item != wanted && !isFinished)
                {
                    orders.Produce(isBuildings ? CommandType.CancelBuilding : CommandType.CancelUnit, item);
                }
            }
        }
    }

    /// <summary>
    /// There is no way back to an income, but nobody gives up: the base is turned into soldiers, and
    /// they attack until the base or the last enemy is gone.
    /// </summary>
    private void FightToTheEnd(ProductionQueue queue)
    {
        AiMemory memory = situation.Memory;
        if (memory.BankruptTick < 0)
        {
            memory.BankruptTick = situation.Tick;
            DropAllBut(null, queue);
        }
        if (queue.Ready)
        {
            Build(queue, null);
        }
        Building? barracks = situation.Buildings.Find(building => situation.Data.Units.Any(unit => unit.ProducerDef == building.Def && unit.IsInfantry));
        if (barracks is null || situation.Player.Credits >= LastStandCredits)
        {
            return;
        }
        if (SellOrder(barracks.Def).FirstOrDefault() is { } sold)
        {
            orders.Use(CommandType.SellBuilding, sold);
        }
    }

    private int RefundOf(Building building) => (int)((long)building.Def.Cost * situation.Data.Rules.Economy.SellRefundPercent
        * building.Health / (100L * building.MaxHealth));

    /// <summary>What to sell in an emergency, least needed first.</summary>
    private IEnumerable<Building> SellOrder(BuildingDef? neededFactory)
    {
        BuildingRole[] roles =
        [
            BuildingRole.Palace, BuildingRole.Spaceport, BuildingRole.Research, BuildingRole.RepairPad, BuildingRole.Radar,
            BuildingRole.Silo, BuildingRole.Turret, BuildingRole.Factory,
        ];
        return roles.SelectMany(role => situation.Buildings.Where(building => building.Def.Role == role && building.Def != neededFactory));
    }

    private void Deploy(BuildingDef hub)
    {
        AiMemory memory = situation.Memory;
        Unit? crawler = situation.Units.Find(unit => unit.Def.DeployDef is not null);
        if (crawler is null)
        {
            memory.DeployCell = -1;
            return;
        }
        TilePoint here = situation.TileOf(crawler);
        bool arrived = memory.DeployCell >= 0
            ? crawler.Cell == memory.DeployCell || crawler.Order == UnitOrder.Idle
            : crawler.Order == UnitOrder.Idle;
        if (arrived && memory.DeployTries * situation.Profile.ThinkInterval < DeployPatience && _sites.IsOpen(here.X - hub.Width / 2, here.Y - hub.Height / 2, hub.Width, hub.Height))
        {
            MoveAside(crawler, here);
            orders.Send(CommandType.Deploy, crawler);
            memory.DeployTries++;
            return;
        }
        if (!arrived)
        {
            return;
        }
        // Nothing happened, or the ground does not fit: try somewhere else.
        memory.DeployTries = 0;
        if (_sites.FindHubSite(here, hub, memory.DeployCell) is { } site)
        {
            memory.DeployCell = situation.CellOf(site);
            orders.Send(CommandType.Move, crawler, site);
        }
    }

    private void MoveAside(Unit crawler, TilePoint here)
    {
        List<Unit> near = [.. situation.Units.Where(unit =>
            unit != crawler && unit.Order == UnitOrder.Idle && Situation.Distance(here, situation.TileOf(unit)) <= 2)];
        orders.Send(CommandType.Move, near, situation.Clamp(
            here.X + 5 * Math.Sign(situation.World.Width / 2 - here.X), here.Y + 5 * Math.Sign(situation.World.Height / 2 - here.Y)));
    }

    private int Build(ProductionQueue queue) => Build(queue, NextGoal());

    private int Build(ProductionQueue queue, BuildingDef? goal)
    {
        AiMemory memory = situation.Memory;
        if (situation.Tick >= memory.BlockedUntil)
        {
            memory.BlockedTypes.Clear();
        }
        if (queue.Items.Count > 0)
        {
            BuildingDef current = situation.Data.Buildings[queue.Items[0]];
            if (queue.Ready)
            {
                Place(current, goal);
            }
            else if (goal is not null && goal != current && current.Role != BuildingRole.Foundation && IsUrgent(goal) && !IsUrgent(current))
            {
                orders.Produce(CommandType.CancelBuilding, current);
            }
            return SavingsFor(current, current.Cost - queue.Paid);
        }
        if (goal is null)
        {
            return 0;
        }
        if (!IsBasic(goal) && situation.Profile.Reserve > 0 && situation.Player.Credits < goal.Cost + situation.Profile.Reserve)
        {
            return 0;
        }
        if (_sites.Find(goal) is not { } site)
        {
            Block(goal);
            return 0;
        }
        if (goal.NeedsFoundation && situation.Profile.LaysFoundations && situation.Player.Credits >= goal.Cost / 2)
        {
            BuildingDef slab = Slab();
            int slabs = situation.CanBuild(slab) ? _sites.CountSlabs(goal, site, slab) : 0;
            for (int i = 0; i < slabs; i++)
            {
                orders.Produce(CommandType.QueueBuilding, slab);
            }
        }
        orders.Produce(CommandType.QueueBuilding, goal);
        return SavingsFor(goal, goal.Cost);
    }

    /// <summary>The economy comes before the army, and the army before luxury until the next wave is ready.</summary>
    private int SavingsFor(BuildingDef def, int left)
    {
        bool armyIsReady = situation.ValueOf(situation.Army) >= situation.Profile.NeededFor(situation.Memory.WaveCount);
        return IsBasic(def) || armyIsReady ? Math.Max(0, left) : 0;
    }

    private BuildingDef Slab() => situation.Data.Buildings.First(def => def.Role == BuildingRole.Foundation);

    private void Place(BuildingDef ready, BuildingDef? goal)
    {
        TilePoint? tile;
        if (ready.Role == BuildingRole.Foundation)
        {
            tile = goal is not null && _sites.Find(goal) is { } site ? _sites.FindSlab(goal, site, ready) : null;
        }
        else
        {
            tile = _sites.Find(ready);
        }
        if (tile is { } found)
        {
            orders.Produce(CommandType.PlaceBuilding, ready, found);
            return;
        }
        orders.Produce(CommandType.CancelBuilding, ready);
        if (ready.Role != BuildingRole.Foundation)
        {
            Block(ready);
        }
    }

    private void Block(BuildingDef def)
    {
        situation.Memory.BlockedTypes.Add(def.Index);
        situation.Memory.BlockedUntil = situation.Tick + BlockedTicks;
    }

    /// <summary>Without power or income nothing else gets done.</summary>
    private bool IsUrgent(BuildingDef def) =>
        (def.Role == BuildingRole.Power && situation.Player.LowPower)
        || (def.Role is BuildingRole.Power or BuildingRole.Refinery && situation.CountOf(def) == 0);

    private BuildingDef? NextGoal()
    {
        BuildingDef power = situation.Data.Buildings.First(def => def.Role == BuildingRole.Power);
        BuildingDef? goal = NextInOrder() ?? NextExtra();
        Player player = situation.Player;
        int needed = player.PowerUsed + (goal?.PowerUsed ?? 0);
        bool wantsPower = goal != power && player.PowerProduced < needed;
        return wantsPower && IsPossible(power) ? power : goal;
    }

    private BuildingDef? NextInOrder()
    {
        var wanted = new int[situation.Data.Buildings.Count];
        foreach (string id in situation.Profile.BuildOrder)
        {
            BuildingDef def = situation.Data.Building(id);
            wanted[def.Index]++;
            if (situation.CountOf(def) < wanted[def.Index] && FirstPossible(def) is { } possible)
            {
                return possible;
            }
            if (def.Role == BuildingRole.Refinery && NeedsSilo() is { } silo)
            {
                return silo;
            }
        }
        return null;
    }

    /// <summary>The building, or the one that has to come before it.</summary>
    private BuildingDef? FirstPossible(BuildingDef def)
    {
        foreach (BuildingDef required in def.RequiresDefs)
        {
            if (situation.CountOf(required) == 0)
            {
                return FirstPossible(required);
            }
        }
        return IsPossible(def) ? def : null;
    }

    private bool IsPossible(BuildingDef def) =>
        def.IsBuildable && (IsBasic(def) || !_isFragile) && !situation.Memory.BlockedTypes.Contains(def.Index) && situation.CanBuild(def);

    private BuildingDef? NeedsSilo()
    {
        BuildingDef silo = situation.Data.Buildings.First(def => def.Role == BuildingRole.Silo);
        Player player = situation.Player;
        bool full = player.StorageCapacity > 0 && player.Stored * 10L >= player.StorageCapacity * 9L;
        return full && situation.CountOf(silo) < MaxSilos && IsPossible(silo) ? silo : null;
    }

    /// <summary>With everything built and credits to spare, an experienced opponent keeps adding defences.</summary>
    private BuildingDef? NextExtra()
    {
        if (!situation.Profile.Experienced || situation.Player.Credits < 4000
            || situation.Buildings.Count(building => building.Def.Role == BuildingRole.Turret) >= 14)
        {
            return null;
        }
        return situation.Data.Buildings
            .Where(def => def.Role == BuildingRole.Turret && IsPossible(def))
            .MinBy(situation.CountOf);
    }

    private void RepairBuildings()
    {
        // Leaves some credits for production, and skips buildings that would only decay again.
        if (situation.Player.Credits < 300)
        {
            return;
        }
        foreach (Building building in situation.Buildings)
        {
            int limit = building.UnsupportedTiles > 0
                ? Math.Min(situation.Profile.RepairBelowPercent, situation.Data.Rules.Foundation.MinHealthPercent - 10)
                : situation.Profile.RepairBelowPercent;
            if (!building.Repairing && building.Health * 100L < building.MaxHealth * (long)limit)
            {
                orders.Use(CommandType.ToggleRepair, building);
            }
        }
    }

    private void FirePalace()
    {
        PalacePower power = situation.Player.Faction.PalacePower;
        if (situation.Player.PalaceCharge < power.ChargeTicks
            || !situation.Buildings.Any(building => building.Def.Role == BuildingRole.Palace))
        {
            return;
        }
        if (power.Type == PalacePowerType.SummonUnits)
        {
            orders.FirePalace(situation.Base);
            return;
        }
        // The missile goes where the most known buildings stand close together.
        BuildingSighting? best = situation.Memory.Buildings.MaxBy(seen => situation.Memory.Buildings
            .Where(other => Situation.Distance(situation.TileOf(seen), situation.TileOf(other)) <= 4)
            .Sum(other => situation.Data.Buildings[other.TypeIndex].Cost + 100));
        if (best is not null)
        {
            orders.FirePalace(situation.TileOf(best));
        }
    }
}
