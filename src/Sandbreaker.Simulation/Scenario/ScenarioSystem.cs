using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Scenario;

/// <summary>Runs a campaign mission: waves, triggers, objectives, victory and defeat.</summary>
public sealed class ScenarioSystem(Simulation sim, Mission mission)
{
    private const int HumanSeat = 0;
    private const int ReliefDelayTicks = 60 * WorldMath.TicksPerSecond;

    private World World => sim.World;
    private ScenarioState State => sim.World.Scenario;

    internal void Update()
    {
        CountLosses();
        UpdateBases();
        SendRelief();
        SendWaves();
        LockPalaces();
        UpdateObjectives();
        FireTriggers();
        CheckEnd();
    }

    /// <summary>The tick when time runs out, or 0 when there is no limit now.</summary>
    public static int TimeLimit(Mission mission, ScenarioState state)
    {
        foreach (MissionFailure failure in mission.Def.Failures)
        {
            if (failure.Type == FailureType.Time && !IsOver(failure, state))
            {
                return Limit(mission, failure);
            }
        }
        return 0;
    }

    /// <summary>The time limit when the mission starts, or 0.</summary>
    public static int TimeLimit(Mission mission) =>
        mission.Def.Failures.Where(failure => failure.Type == FailureType.Time).Select(failure => Limit(mission, failure)).FirstOrDefault();

    private static int Limit(Mission mission, MissionFailure failure) => failure.Amount + failure.IfLeft * mission.Left;

    private static bool IsOver(MissionFailure failure, ScenarioState state) =>
        failure.Until >= 0 && state.Objectives[failure.Until].Status == ObjectiveStatus.Done;

    // ---- Bookkeeping ----

    private void CountLosses()
    {
        foreach (LossCounter counter in State.Losses)
        {
            counter.Lost += counter.Alive.RemoveAll(id => !IsOwned(counter, id));
            if (counter.IsBuilding)
            {
                foreach (Building building in World.Buildings)
                {
                    if (building.Owner == counter.Seat && building.TypeIndex == counter.TypeIndex && !counter.Alive.Contains(building.Id))
                    {
                        counter.Alive.Add(building.Id);
                    }
                }
                continue;
            }
            foreach (Unit unit in World.Units)
            {
                if (unit.TrueOwner == counter.Seat && unit.TypeIndex == counter.TypeIndex && !counter.Alive.Contains(unit.Id))
                {
                    counter.Alive.Add(unit.Id);
                }
            }
        }
    }

    private bool IsOwned(LossCounter counter, int id) => counter.IsBuilding
        ? World.FindBuilding(id)?.Owner == counter.Seat
        : World.FindUnit(id) is not null;

    private LossCounter Counter(int seat, bool isBuilding, int typeIndex) =>
        State.Losses.First(item => item.Seat == seat && item.IsBuilding == isBuilding && item.TypeIndex == typeIndex);

    private bool HasBase(int seat) =>
        World.Buildings.Any(building => building.Owner == seat && building.Def.CountsForSurvival)
        || World.Units.Any(unit => unit.TrueOwner == seat && unit.Def.DeployDef is not null);

    private void UpdateBases()
    {
        for (int seat = 0; seat < mission.Def.Seats.Count; seat++)
        {
            Player player = World.Players[seat];
            if (HasBase(seat))
            {
                State.HasHadBase[seat] = 1;
            }
            else if (seat != HumanSeat && player.IsAlive && State.HasHadBase[seat] != 0 && State.Passive[seat] == 0)
            {
                sim.MatchRules.Eliminate(player);
            }
        }
    }

    private void SendRelief()
    {
        BuildingDef heavyFactory = sim.Data.Building("heavy_factory");
        UnitDef harvester = sim.Data.Units.First(unit => unit.IsHarvester);
        for (int seat = 0; seat < mission.Def.Seats.Count; seat++)
        {
            // Before heavy factories are unlocked the player has no other way to replace a harvester.
            int wanted = mission.Def.Seats[seat].ReliefHarvesters;
            if (seat == HumanSeat && !World.Players[seat].AllowedBuildings.Contains(heavyFactory.Index))
            {
                wanted = Math.Max(wanted, 1);
            }
            Building? refinery = World.Buildings.Find(item => item.Owner == seat && item.Def.Role == BuildingRole.Refinery);
            if (refinery is null || World.Units.Count(unit => unit.TrueOwner == seat && unit.Def.IsHarvester) >= wanted)
            {
                State.ReliefTick[seat] = 0;
            }
            else if (State.ReliefTick[seat] == 0)
            {
                State.ReliefTick[seat] = World.Tick + ReliefDelayTicks;
            }
            else if (World.Tick >= State.ReliefTick[seat])
            {
                ScenarioSetup.Spawn(sim, seat, harvester, new TilePoint(refinery.TileX, refinery.TileY));
                State.ReliefTick[seat] = 0;
            }
        }
    }

    private void SendWaves()
    {
        for (int i = 0; i < mission.Def.Waves.Count; i++)
        {
            MissionWaves waves = mission.Def.Waves[i];
            int sent = State.WavesSent[i];
            if (World.Tick < waves.First + sent * waves.Every || (waves.NeedsBase && World.Players[waves.Seat].Eliminated))
            {
                continue;
            }
            State.WavesSent[i] = sent + 1;
            int size = Math.Min(waves.Size + sent * waves.Growth, waves.MaxSize) + waves.IfLeft * mission.Left;
            for (int unit = 0; unit < waves.Units.Count; unit++)
            {
                int count = (size + waves.Units.Count - 1 - unit) / waves.Units.Count;
                ScenarioSetup.SpawnUnits(sim, mission, waves.Seat, new MissionUnits
                {
                    Unit = waves.Units[unit], Count = count, At = waves.From[sent % waves.From.Count], Attack = waves.To,
                });
            }
        }
    }

    private void LockPalaces()
    {
        for (int seat = 0; seat < State.PalaceLocked.Count; seat++)
        {
            if (State.PalaceLocked[seat] != 0)
            {
                World.Players[seat].PalaceCharge = 0;
            }
        }
    }

    // ---- Objectives ----

    private void UpdateObjectives()
    {
        for (int i = 0; i < mission.Def.Objectives.Count; i++)
        {
            MissionObjective objective = mission.Def.Objectives[i];
            ObjectiveState state = State.Objectives[i];
            if (state.Status != ObjectiveStatus.Open || objective.After.Any(other => State.Objectives[other].Status != ObjectiveStatus.Done))
            {
                continue;
            }
            state.Progress = Measure(objective, state.Progress);
            if (objective.Type == ObjectiveType.NoLosses)
            {
                if (state.Progress > 0)
                {
                    Settle(i, ObjectiveStatus.Failed);
                }
            }
            else if (state.Progress >= objective.Amount)
            {
                state.Progress = objective.Amount;
                Settle(i, ObjectiveStatus.Done);
            }
            else if (objective.IsOptional && objective.Type == ObjectiveType.Capture && TagLosses(objective.Target) > 0)
            {
                Settle(i, ObjectiveStatus.Failed);
            }
        }
    }

    private void Settle(int index, ObjectiveStatus status)
    {
        State.Objectives[index].Status = status;
        sim.Raise(status == ObjectiveStatus.Done ? SimEventType.ObjectiveCompleted : SimEventType.ObjectiveFailed, HumanSeat, typeIndex: index);
    }

    private int Measure(MissionObjective objective, int previous)
    {
        switch (objective.Type)
        {
            case ObjectiveType.Bank:
                return World.Players[HumanSeat].Credits;
            case ObjectiveType.Deliver:
                return World.Players[HumanSeat].Stats.CreditsHarvested;
            case ObjectiveType.DestroyAll:
                return World.Players[objective.Seat].Eliminated ? 1 : 0;
            case ObjectiveType.Destroy when objective.Unit.Length > 0:
                // Nobody is left to replace the units of an eliminated seat.
                return World.Players[objective.Seat].Eliminated
                    ? objective.Amount
                    : Counter(objective.Seat, isBuilding: false, sim.Data.Unit(objective.Unit).Index).Lost;
            case ObjectiveType.Destroy:
                return TagLosses(objective.Target);
            case ObjectiveType.Capture:
                return TagIds(objective.Target).All(id => World.FindBuilding(id)?.Owner == HumanSeat) ? 1 : 0;
            case ObjectiveType.Reach:
                return CountInZone(objective.Zone, objective.Target);
            case ObjectiveType.Hold:
                return CountInZone(objective.Zone, "") > 0 && !EnemyInZone(objective.Zone) ? previous + 1 : previous;
            case ObjectiveType.Survive:
                return World.Tick;
            default:
                return Counter(HumanSeat, isBuilding: false, sim.Data.Unit(objective.Unit).Index).Lost;
        }
    }

    private List<int> TagIds(string tag) => [.. State.TagIds(tag)];

    /// <summary>Tagged entities that are gone, or that the player has taken from their owner.</summary>
    private int TagLosses(string tag) => TagIds(tag).Count(id => World.FindUnit(id) is null
        && (World.FindBuilding(id) is not Building building || IsTakenByPlayer(building)));

    private bool IsTakenByPlayer(Building building) => building.Owner == HumanSeat && !WasPlayers(building.Id);

    /// <summary>The player's own tagged buildings are placed first, so they have the lowest ids.</summary>
    private bool WasPlayers(int id) => mission.Def.Seats[HumanSeat].Buildings.Any(entry => entry.Tag.Length > 0 && TagIds(entry.Tag).Contains(id));

    private bool IsInZone(MissionZone zone, int x, int y)
    {
        TilePoint center = mission.Point(zone.At);
        long radius = zone.Radius * (long)WorldMath.TileSize;
        return WorldMath.DistanceSquared(x, y, center.X * WorldMath.TileSize + WorldMath.HalfTile,
            center.Y * WorldMath.TileSize + WorldMath.HalfTile) <= radius * radius;
    }

    private int CountInZone(string zoneId, string tag)
    {
        MissionZone zone = mission.Zone(zoneId);
        List<int> ids = TagIds(tag);
        return World.Units.Count(unit => unit.Owner == HumanSeat && !unit.Def.IsAircraft && !unit.IsCarried
            && (tag.Length == 0 || ids.Contains(unit.Id)) && IsInZone(zone, unit.X, unit.Y));
    }

    private bool EnemyInZone(string zoneId)
    {
        MissionZone zone = mission.Zone(zoneId);
        return World.Units.Any(unit => !World.AreAllies(unit.Owner, HumanSeat) && !unit.Def.IsAircraft && !unit.IsCarried
            && IsInZone(zone, unit.X, unit.Y));
    }

    // ---- Triggers ----

    private void FireTriggers()
    {
        for (int i = 0; i < mission.Def.Triggers.Count; i++)
        {
            MissionTrigger trigger = mission.Def.Triggers[i];
            if (State.Fired[i] != 0 || !Holds(trigger.When))
            {
                continue;
            }
            State.Fired[i] = 1;
            foreach (MissionSpawn spawn in trigger.Spawn)
            {
                ScenarioSetup.SpawnUnits(sim, mission, spawn.Seat, spawn.Units);
            }
            if (trigger.AttackSeat >= 0)
            {
                List<int> ids = [.. World.Units
                    .Where(unit => unit.Owner == trigger.AttackSeat && !unit.Def.IsHarvester && unit.Def.WeaponDef is not null)
                    .Select(unit => unit.Id)];
                ScenarioSetup.AttackMove(sim, trigger.AttackSeat, ids, mission.Point(trigger.AttackTo));
            }
            if (trigger.RevealSeat >= 0)
            {
                Reveal(trigger.RevealSeat);
            }
            if (trigger.UnlockPalaceSeat >= 0)
            {
                Player player = World.Players[trigger.UnlockPalaceSeat];
                State.PalaceLocked[player.Seat] = 0;
                player.PalaceCharge = player.Faction.PalacePower.ChargeTicks - 1;
            }
            if (trigger.Message)
            {
                sim.Raise(SimEventType.MissionMessage, HumanSeat, typeIndex: i);
            }
        }
    }

    private bool Holds(MissionCondition when)
    {
        Player human = World.Players[HumanSeat];
        PlayerView view = sim.View(HumanSeat);
        switch (when.Type)
        {
            case ConditionType.Time:
                return World.Tick >= when.Amount;
            case ConditionType.TimeLeft:
                int limit = TimeLimit(mission, State);
                return limit > 0 && limit - World.Tick <= when.Amount;
            case ConditionType.ObjectivesDone:
                return when.Objectives.Count(index => State.Objectives[index].Status == ObjectiveStatus.Done) >= when.Amount;
            case ConditionType.Progress:
                return State.Objectives[when.Objectives[0]].Progress >= when.Amount;
            case ConditionType.Contested:
                ObjectiveState hold = State.Objectives[when.Objectives[0]];
                return hold.Progress > 0 && hold.Status == ObjectiveStatus.Open
                    && EnemyInZone(mission.Def.Objectives[when.Objectives[0]].Zone);
            case ConditionType.ZoneEntered:
                return CountInZone(when.Zone, when.Target) >= when.Amount;
            case ConditionType.Seen when when.Target.Length > 0:
                return TagIds(when.Target).Any(id => (World.FindUnit(id) is Unit unit && view.CanSee(unit))
                    || (World.FindBuilding(id) is Building building && view.CanSee(building)));
            case ConditionType.Seen:
                return World.Units.Any(unit => unit.Owner == when.Seat && view.CanSee(unit))
                    || World.Buildings.Any(building => building.Owner == when.Seat && view.CanSee(building));
            case ConditionType.BeastSeen:
                return World.Beasts.Any(view.CanSee);
            case ConditionType.BeastAte:
                int eaten = sim.Data.Unit(when.Unit).Index;
                return sim.Events.Any(item => item.Type == SimEventType.BeastAte && item.Seat == when.Seat && item.TypeIndex == eaten);
            case ConditionType.Lost when when.Unit.Length > 0:
                return Counter(when.Seat, isBuilding: false, sim.Data.Unit(when.Unit).Index).Lost >= when.Amount;
            case ConditionType.Lost when when.Building.Length > 0:
                return Counter(when.Seat, isBuilding: true, sim.Data.Building(when.Building).Index).Lost >= when.Amount;
            case ConditionType.Lost:
                return TagLosses(when.Target) >= when.Amount;
            case ConditionType.Damaged:
                return TagIds(when.Target).Any(id =>
                    (World.FindUnit(id) is Unit unit && IsBelow(unit.Health, unit.MaxHealth, when.Amount))
                    || (World.FindBuilding(id) is Building building && IsBelow(building.Health, building.MaxHealth, when.Amount)));
            case ConditionType.UnitHurt:
                return World.Units.Any(unit => unit.Owner == when.Seat && unit.Def.Id == when.Unit && unit.Health < unit.MaxHealth);
            case ConditionType.StorageFull:
                return human.StorageCapacity > 0 && human.Stored >= human.StorageCapacity;
            case ConditionType.LowPower:
                return human.LowPower;
            case ConditionType.Delivered:
                return World.Players[when.Seat].Stats.CreditsHarvested >= when.Amount;
            case ConditionType.Owns:
                return World.Buildings.Any(building => building.Owner == HumanSeat && building.Def.Id == when.Building);
            case ConditionType.Eliminated:
                return when.Seat >= 0
                    ? World.Players[when.Seat].Eliminated
                    : World.Players.Count(player => player.Eliminated && player.Seat != HumanSeat) >= when.Amount;
            case ConditionType.FieldLow:
                return IsFieldLow(mission.Zone(when.Zone), when.Amount);
            default:
                return human.Stats.UnitsKilled + human.Stats.BuildingsDestroyed >= when.Amount;
        }
    }

    private static bool IsBelow(int health, int maxHealth, int percent) => (long)health * 100 < (long)maxHealth * percent;

    private bool IsFieldLow(MissionZone zone, int percent)
    {
        TilePoint center = mission.Point(zone.At);
        long left = 0, full = 0;
        for (int y = Math.Max(0, center.Y - zone.Radius); y <= Math.Min(World.Height - 1, center.Y + zone.Radius); y++)
        {
            for (int x = Math.Max(0, center.X - zone.Radius); x <= Math.Min(World.Width - 1, center.X + zone.Radius); x++)
            {
                left += World.Crystal[World.CellOf(x, y)];
                full += World.CrystalMax[World.CellOf(x, y)];
            }
        }
        return left * 100 < full * percent;
    }

    private void Reveal(int seat)
    {
        const int radius = 5;
        byte[] vision = World.Players[HumanSeat].Vision;
        foreach (Building building in World.Buildings.Where(item => item.Owner == seat))
        {
            for (int y = building.TileY - radius; y < building.TileY + building.Def.Height + radius; y++)
            {
                for (int x = building.TileX - radius; x < building.TileX + building.Def.Width + radius; x++)
                {
                    if (World.InBounds(x, y) && vision[World.CellOf(x, y)] == Player.Unexplored)
                    {
                        vision[World.CellOf(x, y)] = Player.Explored;
                    }
                }
            }
        }
    }

    // ---- The end ----

    private void CheckEnd()
    {
        if (HasFailed())
        {
            sim.MatchRules.Finish(mission.Def.Seats.First(seat => seat.Team != mission.Def.Seats[HumanSeat].Team).Team);
            return;
        }
        for (int i = 0; i < mission.Def.Objectives.Count; i++)
        {
            if (!mission.Def.Objectives[i].IsOptional && State.Objectives[i].Status != ObjectiveStatus.Done)
            {
                return;
            }
        }
        for (int i = 0; i < mission.Def.Objectives.Count; i++)
        {
            if (mission.Def.Objectives[i].Type == ObjectiveType.NoLosses && State.Objectives[i].Status == ObjectiveStatus.Open)
            {
                Settle(i, ObjectiveStatus.Done);
            }
        }
        sim.MatchRules.Finish(mission.Def.Seats[HumanSeat].Team);
    }

    private bool HasFailed()
    {
        // A mission that starts without a base is lost with the last unit instead.
        if (State.HasHadBase[HumanSeat] != 0 ? !HasBase(HumanSeat) : !World.Units.Any(unit => unit.TrueOwner == HumanSeat))
        {
            return true;
        }
        foreach (MissionFailure failure in mission.Def.Failures)
        {
            if (IsOver(failure, State))
            {
                continue;
            }
            bool failed = failure.Type switch
            {
                FailureType.Lose => TagIds(failure.Target).Count(id => World.FindUnit(id) is not null || World.FindBuilding(id) is not null) < failure.Amount,
                FailureType.Time => World.Tick >= Limit(mission, failure),
                _ => World.Players[failure.Seat].Stats.CreditsHarvested >= failure.Amount,
            };
            if (failed)
            {
                return true;
            }
        }
        return false;
    }

}
