using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>Keeps the factories busy with harvesters, scouts and an army that fits the enemy.</summary>
internal sealed class UnitProducer(Situation situation, Orders orders)
{
    /// <summary>Guards to have while the credits go to the economy.</summary>
    private const int OpeningArmyValue = 600;
    private const int OpeningHarvesters = 3;
    /// <summary>Drones wait for a wave or an intruder, and count outside the army limit.</summary>
    private const int MaxDrones = 6;

    public void Run(int savings)
    {
        // In a last stand there is nothing left to save for: every credit becomes a soldier.
        bool isLastStand = situation.Memory.BankruptTick >= 0;
        List<UnitDef> essentials = isLastStand ? [] : Essentials();
        int reserve = isLastStand || situation.Threats.Count > 0 ? 0 : situation.Profile.Reserve;
        int free = situation.Player.Credits - (isLastStand ? 0 : savings) - reserve;
        int armyLimit = !isLastStand && IsOpening() && situation.Threats.Count == 0 ? OpeningArmyValue : situation.Profile.ArmyLimitAt(situation.Tick);
        bool armyIsFull = situation.ValueOf(situation.Army) + QueuedValue() >= armyLimit;
        List<BuildingDef> idle = [];
        foreach (ProductionQueue queue in situation.Player.Queues)
        {
            BuildingDef producer = situation.Data.Buildings[queue.ProducerIndex];
            if (producer.Role == BuildingRole.FabricationHub || situation.CountOf(producer) == 0
                || queue.Items.Count >= situation.Profile.QueueLength)
            {
                continue;
            }
            if (essentials.Find(def => def.ProducerDef == producer && situation.CanBuild(def)) is { } essential)
            {
                orders.Produce(CommandType.QueueUnit, essential);
            }
            else
            {
                idle.Add(producer);
            }
        }
        if (!armyIsFull)
        {
            free = BuyFighters(idle, free);
        }
        if (!armyIsFull)
        {
            OrderFromSpaceport(free);
        }
        SetRallyPoints();
    }

    /// <summary>
    /// Decides on one unit at a time for all factories together, and saves until it can be paid. If each
    /// factory bought what it could afford at the moment, the cheapest units would take every credit.
    /// Returns the credits that are left.
    /// </summary>
    private int BuyFighters(List<BuildingDef> idle, int free)
    {
        AiMemory memory = situation.Memory;
        while (idle.Count > 0)
        {
            UnitDef? next = memory.NextFighter >= 0 ? situation.Data.Units[memory.NextFighter] : null;
            if (next is null || !idle.Contains(next.ProducerDef!) || !situation.CanBuild(next)
                || (situation.Threats.Count > 0 && situation.Rules.CostOf(situation.Seat, next) > free))
            {
                // With enemies at the door there is no time to save.
                next = ChooseFighter(idle, situation.Threats.Count > 0 ? free : int.MaxValue);
                memory.NextFighter = next?.Index ?? -1;
            }
            if (next is null)
            {
                return free;
            }
            int cost = situation.Rules.CostOf(situation.Seat, next);
            if (cost > free)
            {
                return 0;
            }
            orders.Produce(CommandType.QueueUnit, next);
            free -= cost;
            memory.NextFighter = -1;
            idle.Remove(next.ProducerDef!);
        }
        return free;
    }

    private int QueuedValue() => situation.Player.Queues
        .Where(queue => situation.Data.Buildings[queue.ProducerIndex].Role != BuildingRole.FabricationHub)
        .Sum(queue => queue.Items.Select(item => situation.Data.Units[item]).Where(IsFighter).Sum(situation.ValueOf));

    /// <summary>The first harvesters pay for everything else, so an early army costs more than it gives.</summary>
    private bool IsOpening() => situation.Harvesters.Count < Math.Min(OpeningHarvesters, situation.Profile.Harvesters);

    /// <summary>Units to have whatever the army looks like, most important first.</summary>
    private List<UnitDef> Essentials()
    {
        AiProfile profile = situation.Profile;
        List<UnitDef> wanted = [];
        foreach (UnitDef def in situation.Data.Units)
        {
            int limit = 0;
            if (def.DeployDef is not null)
            {
                limit = situation.Buildings.Any(building => building.Def.Role == BuildingRole.FabricationHub) ? 0 : 1;
            }
            else if (def.IsHarvester)
            {
                limit = Math.Min(profile.Harvesters, 2 * situation.Buildings.Count(building => building.Def.Role == BuildingRole.Refinery));
            }
            else if (def.Kind == Ids.Scout)
            {
                limit = !IsOpening() && (profile.Experienced || situation.Memory.Buildings.Count == 0) ? 1 : 0;
            }
            else if (def.CarriesHarvesters)
            {
                limit = profile.Experienced && situation.Harvesters.Count >= 3 ? 1 : 0;
            }
            else if (def.Kind == Ids.Engineer)
            {
                bool canCapture = profile.Experienced && situation.Memory.WaveCount >= 2;
                limit = canCapture || (!IsOpening() && new Entrenchment(situation).HasWork) ? 1 : 0;
            }
            if (Existing(def) < limit)
            {
                wanted.Add(def);
            }
        }
        return [.. wanted.OrderBy(def => def.DeployDef is not null ? 0 : def.IsHarvester ? 1 : 2)];
    }

    private int Existing(UnitDef def) =>
        situation.World.Units.Count(unit => unit.TrueOwner == situation.Seat && unit.TypeIndex == def.Index)
        + situation.Player.Queues.Where(queue => queue.ProducerIndex == def.ProducerDef?.Index).Sum(queue => queue.Items.Count(item => item == def.Index))
        + situation.Player.Deliveries.Count(delivery => delivery.UnitType == def.Index);

    private static bool IsFighter(UnitDef def) =>
        def.WeaponDef is { } weapon && (!weapon.SelfDestruct || def.IsDrone) && def.Kind != Ids.Scout;

    private UnitDef? ChooseFighter(List<BuildingDef> producers, int limit)
    {
        List<UnitDef> choices = [.. situation.Data.Units.Where(def =>
            IsFighter(def) && def.ProducerDef is not null && producers.Contains(def.ProducerDef) && situation.CanBuild(def)
            && situation.Rules.CostOf(situation.Seat, def) <= limit && (!def.IsDrone || Existing(def) < MaxDrones))];
        long[] weights = [.. choices.Select(Weight)];
        long total = weights.Sum();
        if (total <= 0)
        {
            return null;
        }
        long roll = situation.Memory.Random.Next((int)Math.Min(total, int.MaxValue));
        for (int i = 0; i < choices.Count; i++)
        {
            roll -= weights[i];
            if (roll < 0)
            {
                return choices[i];
            }
        }
        return choices[^1];
    }

    /// <summary>How often to pick a unit. The armies stay mixed, as even a poor choice has some weight.</summary>
    private long Weight(UnitDef def)
    {
        if (!situation.Profile.Experienced)
        {
            return 10;
        }
        // Strength per credit alone favours crowds of the cheapest soldiers, who die before they all get to
        // fire. The cost evens that out.
        long worth = Worth(def, situation.Memory.ArmorSeen);
        return 1 + worth * worth * def.Cost / 10000;
    }

    /// <summary>Fighting strength per credit against a mix of armor types.</summary>
    internal static int Worth(UnitDef def, IReadOnlyList<int> armorSeen)
    {
        WeaponDef weapon = def.WeaponDef!;
        if (weapon.Effect == WeaponEffect.Convert)
        {
            return 80;
        }
        // Before anything has been seen, expect a bit of everything.
        long damage = 0, seen = 0;
        for (int armor = 0; armor < armorSeen.Count; armor++)
        {
            int expected = armor == (int)ArmorType.Aircraft ? 0 : 500;
            long amount = expected + armorSeen[armor];
            damage += amount * weapon.DamageVsPercent.For((ArmorType)armor);
            seen += amount;
        }
        long perSecond = damage / seen * weapon.Damage * WorldMath.TicksPerSecond / Math.Max(1, weapon.CooldownTicks);
        if (weapon.SplashRadius > 0)
        {
            perSecond += perSecond / 4;
        }
        // Range counts as extra health: the unit fires before it is fired at.
        long toughness = def.Health + weapon.Range / 50;
        if (def.IsAircraft && !def.IsDrone)
        {
            // Few weapons reach into the air.
            toughness *= 4;
        }
        return (int)Math.Min(1000, WorldMath.Sqrt(perSecond * toughness) * 100 / Math.Max(1, def.Cost));
    }

    private void OrderFromSpaceport(int free)
    {
        if (situation.Profile.SpaceportPricePercent == 0 || situation.Player.Deliveries.Count > 0
            || !situation.Buildings.Any(building => building.Def.Role == BuildingRole.Spaceport))
        {
            return;
        }
        UnitDef? best = null;
        int bestPercent = situation.Profile.SpaceportPricePercent + 1;
        foreach (UnitDef def in situation.Data.Units)
        {
            if (!def.SpaceportStock || !def.IsFor(situation.Player.Faction) || !IsFighter(def))
            {
                continue;
            }
            int price = situation.Rules.SpaceportPrice(situation.Seat, def);
            int percent = price * 100 / Math.Max(1, situation.Rules.CostOf(situation.Seat, def));
            if (percent < bestPercent && price * 2 <= free)
            {
                best = def;
                bestPercent = percent;
            }
        }
        if (best is not null)
        {
            orders.Produce(CommandType.OrderFromSpaceport, best);
        }
    }

    private void SetRallyPoints()
    {
        TilePoint? point = null;
        foreach (Building building in situation.Buildings)
        {
            if (building.Def.Role != BuildingRole.Factory || building.RallyCell >= 0)
            {
                continue;
            }
            point ??= new SitePlanner(situation).Front();
            orders.Use(CommandType.SetRally, building, point.Value);
        }
    }
}
