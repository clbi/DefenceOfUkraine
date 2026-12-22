using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>
/// Splits the army in three: the wave attacks bases, the raid hunts harvesters, and everyone else
/// guards the home base until the next wave leaves.
/// </summary>
internal sealed class ArmyCommander(Situation situation, Orders orders)
{
    private const int GatherTiles = 7;
    private const int StagingTiles = 16;
    private const int GatheringTicks = 900;
    private const int WaveTicks = 7200;
    /// <summary>How long after beating off an attack the enemy counts as weakened.</summary>
    private const int CounterTicks = 600;
    /// <summary>How long a wave that is ready waits for the allies to be ready too.</summary>
    private const int AllyPatience = 2400;
    private const int RaidTicks = 3600;
    private const int RaiderSpeed = 150;

    private readonly AiMemory _memory = situation.Memory;
    private readonly AiProfile _profile = situation.Profile;
    private readonly List<Unit> _wave = [];
    private readonly List<Unit> _raid = [];
    private readonly List<Unit> _home = [];

    public void Run()
    {
        Sort();
        SendToRepairs();
        SendSpecialists();
        if (!situation.Enemies().Any())
        {
            return;
        }
        Defend();
        RunWave();
        RunRaid();
        if (_profile.Experienced)
        {
            new FireControl(situation, orders).Run([.. _wave, .. _home, .. _raid]);
        }
    }

    private void Sort()
    {
        foreach (Unit unit in situation.Army)
        {
            (_memory.Wave.Contains(unit.Id) ? _wave : _memory.Raid.Contains(unit.Id) ? _raid : _home).Add(unit);
        }
        Remember();
    }

    private void Remember()
    {
        _memory.Wave.Clear();
        _memory.Wave.AddRange(_wave.Select(unit => unit.Id));
        _memory.Raid.Clear();
        _memory.Raid.AddRange(_raid.Select(unit => unit.Id));
    }

    private static List<Unit> Idle(List<Unit> units) => [.. units.Where(unit => unit.Order == UnitOrder.Idle)];

    private TilePoint CenterOf(List<Unit> units) => new(
        units.Sum(unit => situation.TileOf(unit).X) / units.Count, units.Sum(unit => situation.TileOf(unit).Y) / units.Count);

    private void SendToRepairs()
    {
        // Units stay on the list until they are nearly whole, or they would leave the pad half repaired.
        bool canRepair = _profile.RetreatPercent > 0 && situation.Buildings.Any(building => building.Def.Role == BuildingRole.RepairPad)
            && situation.Player.Credits > 0;
        List<Unit> damaged = [.. situation.Army.Where(unit => canRepair && unit.Def.IsVehicle
            && unit.Health * 100L < unit.MaxHealth * (_memory.InRepair.Contains(unit.Id) ? 90L : 35L))];
        List<Unit> sent = [.. damaged.Where(unit => !_memory.InRepair.Contains(unit.Id))];
        _memory.InRepair.Clear();
        _memory.InRepair.AddRange(damaged.Select(unit => unit.Id));
        // One at a time fits on the pad centre, so those left waiting beside it ask again.
        orders.Send(CommandType.Repair, [.. damaged.Where(unit => sent.Contains(unit) || (unit.Order == UnitOrder.Idle && !IsOnPad(unit)))]);
        _wave.RemoveAll(damaged.Contains);
        _raid.RemoveAll(damaged.Contains);
        _home.RemoveAll(damaged.Contains);
        Remember();
    }

    private bool IsOnPad(Unit unit) =>
        situation.Buildings.Any(building => building.Def.Role == BuildingRole.RepairPad
            && building.Covers(situation.World.CellX(unit.Cell), situation.World.CellY(unit.Cell)));

    /// <summary>Saboteurs go for the most expensive building known, engineers for one within reach of the wave.</summary>
    private void SendSpecialists()
    {
        foreach (Unit unit in situation.Units)
        {
            if (unit.Order != UnitOrder.Idle)
            {
                continue;
            }
            if (unit.Def.IsDrone)
            {
                SendDrone(unit);
            }
            else if (unit.Def.WeaponDef is { SelfDestruct: true })
            {
                BuildingSighting? target = _memory.Buildings.MaxBy(seen => situation.Data.Buildings[seen.TypeIndex].Cost);
                if (target is not null && situation.EnemyBuildings.Any(building => building.Id == target.Id))
                {
                    orders.Send(CommandType.Attack, unit, target: target.Id);
                }
                else if (target is not null)
                {
                    orders.Send(CommandType.Move, unit, situation.TileOf(target));
                }
            }
            else if (unit.Def.CanCapture && _memory.WavePhase == WavePhase.Assault && _wave.Count > 0)
            {
                TilePoint front = CenterOf(_wave);
                Building? target = situation.EnemyBuildings
                    .Where(building => building.Def.CountsForSurvival && building.Def.Role != BuildingRole.Turret
                        && Situation.Distance(front, Situation.TileOf(building)) <= StagingTiles)
                    .MaxBy(building => building.Def.Cost);
                if (target is not null)
                {
                    orders.Send(CommandType.Capture, unit, target: target.Id);
                }
            }
        }
    }

    /// <summary>Drones meet intruders and follow the wave into its fights. They pick their targets themselves.</summary>
    private void SendDrone(Unit drone)
    {
        TilePoint here = situation.TileOf(drone);
        if (situation.Threats.Count > 0)
        {
            orders.Send(CommandType.AttackMove, drone, situation.TileOf(situation.Threats.MinBy(threat => Situation.Distance(here, situation.TileOf(threat)))!));
        }
        else if (_memory.WavePhase == WavePhase.Assault && _wave.Count > 0)
        {
            Unit front = _wave.MinBy(unit => Situation.Distance(situation.TileOf(_memory.WaveCell), situation.TileOf(unit)))!;
            orders.Send(CommandType.AttackMove, drone, situation.TileOf(front));
        }
    }

    private void Defend()
    {
        TilePoint gather = new SitePlanner(situation).Front();
        var trench = new Entrenchment(situation);
        trench.Dig(orders);
        if (situation.Threats.Count == 0)
        {
            List<Unit> away = [.. Idle(_home).Where(unit => Situation.Distance(gather, situation.TileOf(unit)) > GatherTiles)];
            orders.Send(CommandType.AttackMove, away, gather);
            trench.Man(orders, _home.Except(away));
            return;
        }

        if (situation.ValueOf(situation.Threats) * 2 >= _profile.NeededFor(_memory.WaveCount))
        {
            _memory.AttackedTick = situation.Tick;
        }
        Unit nearest = situation.Threats.MinBy(threat => Situation.Distance(situation.Base, situation.TileOf(threat)))!;
        TilePoint place = situation.TileOf(nearest);
        if (_profile.Experienced && Situation.Distance(situation.Base, place) > 2 * GatherTiles
            && situation.ValueOf(situation.Threats) > situation.ValueOf(_home))
        {
            // Too strong to meet in the open. The turrets at home make up for it.
            orders.Send(CommandType.Move, [.. _home.Where(unit => Situation.Distance(gather, situation.TileOf(unit)) > GatherTiles
                && (unit.Order != UnitOrder.Move || unit.OrderCell < 0
                    || Situation.Distance(gather, situation.TileOf(unit.OrderCell)) > GatherTiles))], gather);
            return;
        }
        orders.Send(CommandType.AttackMove, [.. _home.Where(unit => !IsHeadingFor(unit, place) && !trench.ShouldStay(unit))], place);

        // The base is worth more than an attack that has not got anywhere yet.
        int danger = situation.ValueOf(situation.Threats);
        bool isOwnBase = Situation.Distance(situation.Base, place) <= 2 * GatherTiles;
        if (_profile.Experienced && isOwnBase && _memory.WavePhase == WavePhase.Gathering && danger > 2 * situation.ValueOf(_home))
        {
            EndWave();
        }
    }

    private bool IsHeadingFor(Unit unit, TilePoint place) =>
        unit.Order == UnitOrder.Attack
        || (unit.Order == UnitOrder.AttackMove && unit.OrderCell >= 0 && Situation.Distance(situation.TileOf(unit.OrderCell), place) <= 5)
        || (unit.AttackTarget != 0 && Situation.Distance(situation.TileOf(unit), place) <= 5);

    // ---- The wave ----

    private void RunWave()
    {
        if (_memory.WavePhase == WavePhase.None)
        {
            TryLaunch();
            return;
        }
        if (_wave.Count == 0 || IsBeaten() || situation.Tick - _memory.WavePhaseTick > WaveTicks)
        {
            EndWave();
            return;
        }
        if (_memory.WavePhase == WavePhase.Gathering)
        {
            TilePoint staging = situation.TileOf(_memory.WaveCell);
            bool gathered = HasGathered(situation.Player)
                && Partners().All(ally => !IsGathering(ally) || ally.Ai.WaveSeat != _memory.WaveSeat || HasGathered(ally));
            bool met = situation.EnemyUnits.Any(enemy => Situation.Distance(CenterOf(_wave), situation.TileOf(enemy)) <= GatherTiles);
            // Late units catch up during the assault. The timer covers staging tiles nobody can reach.
            if (gathered || met || situation.Tick - _memory.WavePhaseTick > GatheringTicks)
            {
                SetPhase(WavePhase.Assault);
                ChooseTarget(CenterOf(_wave));
                Advance(_wave);
            }
            else
            {
                orders.Send(CommandType.AttackMove, Idle(_wave), staging);
            }
            return;
        }
        Assault();
    }

    /// <summary>
    /// Little is left of the wave, and the enemies known around it are worth more. A wave that has beaten
    /// the defenders stays, however few it has left, or they would have time to start over. Late in the
    /// match no wave turns back at all.
    /// </summary>
    private bool IsBeaten()
    {
        int value = situation.ValueOf(_wave);
        if (value * 100L >= _memory.WaveStartValue * (long)_profile.RetreatPercent || !HasFactory() || IsLate || _memory.BankruptTick >= 0)
        {
            return false;
        }
        TilePoint here = CenterOf(_wave);
        int units = situation.EnemyUnits
            .Where(enemy => enemy.Def.WeaponDef is not null && Situation.Distance(here, situation.TileOf(enemy)) <= StagingTiles)
            .Sum(enemy => situation.ValueOf(enemy.Def));
        int turrets = _memory.Buildings
            .Where(seen => situation.Data.Buildings[seen.TypeIndex].WeaponDef is not null && Situation.Distance(here, situation.TileOf(seen)) <= GatherTiles)
            .Sum(seen => situation.Data.Buildings[seen.TypeIndex].Cost);
        return units + turrets > value;
    }

    private bool IsLate => situation.Tick >= AiProfile.LateGameTick;

    private bool HasFactory() => situation.Buildings.Any(building => building.Def.Role == BuildingRole.Factory);

    private void SetPhase(WavePhase phase)
    {
        _memory.WavePhase = phase;
        _memory.WavePhaseTick = situation.Tick;
    }

    private void TryLaunch()
    {
        int value = situation.ValueOf(_home);
        if (_home.Count == 0 || situation.Threats.Count > 0)
        {
            return;
        }
        // Without factories or income waiting only makes it worse, so everything goes.
        if ((HasFactory() && _memory.BankruptTick < 0) || situation.Tick < _profile.FirstWaveTick)
        {
            int needed = _profile.NeededFor(_memory.WaveCount);
            int earliest = Math.Max(_memory.NextWaveTick, _profile.FirstWaveTick);
            bool isCunning = _profile.RetreatPercent > 0 || IsLate;
            bool isWeakened = _memory.AttackedTick >= 0 && situation.Tick - _memory.AttackedTick <= CounterTicks;
            if (isCunning && (AllyIsAttacking() || isWeakened))
            {
                // Two attacks at the same time are worth more than two in a row, and an enemy who has
                // just lost an army is easier to beat than one who has had time to build the next.
                needed = needed * 6 / 10;
                earliest = _profile.FirstWaveTick;
            }
            else if (isCunning && situation.Tick < earliest + AllyPatience && Partners().Any(IsStillPreparing))
            {
                return;
            }
            if (situation.Tick < earliest || value < needed)
            {
                return;
            }
        }
        if ((Partners().FirstOrDefault(IsGathering)?.Ai.WaveSeat ?? ChooseEnemy()) is not { } enemy)
        {
            return;
        }
        _memory.WaveSeat = enemy;
        int wanted = _profile.AttacksWithAll || IsLate || _memory.BankruptTick >= 0 ? value : _profile.NeededFor(_memory.WaveCount);
        foreach (Unit unit in _home)
        {
            if (wanted > 0)
            {
                _wave.Add(unit);
                wanted -= situation.ValueOf(unit.Def);
            }
        }
        _home.RemoveAll(_wave.Contains);
        _memory.WaveStartValue = situation.ValueOf(_wave);
        _memory.WaveCount++;
        Remember();
        ChooseTarget(situation.Base);
        TilePoint goal = situation.TileOf(_memory.WaveCell);
        _memory.WaveCell = situation.CellOf(StagingFor(goal));
        SetPhase(WavePhase.Gathering);
        orders.Send(CommandType.AttackMove, _wave, situation.TileOf(_memory.WaveCell));
    }

    /// <summary>A place short of the target where the slow units catch up with the fast ones.</summary>
    private TilePoint StagingFor(TilePoint goal)
    {
        TilePoint from = situation.Base;
        UnitDef slowest = _wave.MinBy(unit => unit.Def.Speed)!.Def;
        int distance = Situation.Distance(from, goal);
        for (int back = StagingTiles; back < distance; back += 2)
        {
            var tile = new TilePoint(goal.X + (from.X - goal.X) * back / distance, goal.Y + (from.Y - goal.Y) * back / distance);
            if (situation.Rules.CanEnter(slowest, tile.X, tile.Y))
            {
                return tile;
            }
        }
        return goal;
    }

    private void EndWave()
    {
        orders.Send(CommandType.Move, _wave, new SitePlanner(situation).Front());
        _home.AddRange(_wave);
        _wave.Clear();
        Remember();
        _memory.WavePhase = WavePhase.None;
        _memory.WaveBuilding = 0;
        _memory.NextWaveTick = situation.Tick + _profile.WaveInterval;
    }

    private void Assault()
    {
        TilePoint here = CenterOf(_wave);
        bool targetLeft = _memory.WaveBuilding != 0
            ? _memory.Buildings.Any(seen => seen.Id == _memory.WaveBuilding)
            : !situation.IsVisible(situation.TileOf(_memory.WaveCell)) && !_memory.Buildings.Any(seen => seen.Owner == _memory.WaveSeat);
        if (!targetLeft)
        {
            if (!situation.Enemies().Any(enemy => enemy.Seat == _memory.WaveSeat))
            {
                _memory.WaveSeat = ChooseEnemy() ?? -1;
            }
            ChooseTarget(here);
            // A wave that keeps finding targets is getting somewhere.
            _memory.WavePhaseTick = situation.Tick;
            Advance(_wave);
        }
        else
        {
            Advance(Idle(_wave));
        }

        // Late in the match even a handful goes at once, to keep up the pressure.
        int reinforcements = situation.ValueOf(_home);
        if ((_profile.Experienced || IsLate) && reinforcements * (IsLate ? 8 : 3) >= _memory.WaveStartValue && situation.Threats.Count == 0)
        {
            Advance(_home);
            _memory.WaveStartValue = Math.Max(IsLate ? _memory.WaveStartValue : 0, situation.ValueOf(_wave) + reinforcements);
            _wave.AddRange(_home);
            _home.Clear();
            Remember();
        }
    }

    /// <summary>Moves on to the target, and fires at it once it is close.</summary>
    private void Advance(List<Unit> units)
    {
        TilePoint goal = situation.TileOf(_memory.WaveCell);
        bool seen = situation.EnemyBuildings.Any(building => building.Id == _memory.WaveBuilding);
        List<Unit> close = [.. units.Where(unit => seen && Situation.Distance(goal, situation.TileOf(unit)) <= GatherTiles)];
        orders.Send(CommandType.Attack, close, target: _memory.WaveBuilding);
        orders.Send(CommandType.AttackMove, [.. units.Except(close)], goal);
    }

    private void ChooseTarget(TilePoint from)
    {
        // Turrets are in the way of everything behind them, so they count as closer.
        BuildingSighting? next = _memory.Buildings
            .Where(seen => seen.Owner == _memory.WaveSeat && situation.Data.Buildings[seen.TypeIndex].CountsForSurvival)
            .MinBy(seen => Situation.Distance(from, situation.TileOf(seen))
                - (situation.Data.Buildings[seen.TypeIndex].Role == BuildingRole.Turret ? 3 : 0));
        if (next is not null)
        {
            _memory.WaveBuilding = next.Id;
            _memory.WaveCell = situation.CellOf(situation.TileOf(next));
            return;
        }
        // Nothing known: look where the enemy began, then search the map.
        _memory.WaveBuilding = 0;
        TilePoint? start = _memory.WaveSeat >= 0 ? situation.StartOf(_memory.WaveSeat) : null;
        _memory.WaveCell = situation.CellOf(start is { } tile && !situation.IsExplored(tile) ? tile : situation.RandomSearchTile());
    }

    /// <summary>Allied computer opponents. They tell each other what they are up to, as people in a team do.</summary>
    private IEnumerable<Player> Partners() => situation.Allies().Where(ally => ally.Controller is not (Controller.Human or Controller.Empty));

    private static bool IsGathering(Player ally) => ally.Ai.WavePhase == WavePhase.Gathering;

    /// <summary>The ally has an army on the way to being large enough, but not yet.</summary>
    private bool IsStillPreparing(Player ally)
    {
        AiProfile profile = AiProfile.For(ally.Controller);
        int army = situation.ValueOf(situation.World.Units.Where(unit => unit.Owner == ally.Seat && unit.Def.WeaponDef is not null));
        return ally.Ai.WavePhase == WavePhase.None && ally.Ai.BankruptTick < 0
            && (situation.Tick < Math.Max(ally.Ai.NextWaveTick, profile.FirstWaveTick) || army < profile.NeededFor(ally.Ai.WaveCount) * 6 / 10);
    }

    private bool HasGathered(Player player)
    {
        TilePoint staging = situation.TileOf(player.Ai.WaveCell);
        List<Unit> wave = [.. player.Ai.Wave.Select(situation.World.FindUnit).OfType<Unit>()];
        return wave.Count(unit => Situation.Distance(staging, situation.TileOf(unit)) <= GatherTiles) * 10 >= wave.Count * 7;
    }

    private bool AllyIsAttacking() => Partners().Any(IsGathering) || situation.Allies().Any(ally => situation.Enemies().Any(enemy => HasTroopsAt(ally.Seat, enemy.Seat)));

    /// <summary>True when an ally, human or not, has several units at an enemy base.</summary>
    private bool HasTroopsAt(int ally, int enemy)
    {
        TilePoint? place = PlaceOf(enemy);
        return place is { } tile && situation.World.Units.Count(unit =>
            unit.Owner == ally && unit.Def.WeaponDef is not null && Situation.Distance(tile, situation.TileOf(unit)) <= 2 * StagingTiles) >= 4;
    }

    private TilePoint? PlaceOf(int enemy)
    {
        BuildingSighting? seen = _memory.Buildings.Find(item => item.Owner == enemy);
        return seen is not null ? situation.TileOf(seen) : situation.StartOf(enemy);
    }

    /// <summary>
    /// Close enemies, those who attacked and those the team already fights come first. The distance
    /// is counted from the whole team, so that allies tend to agree. A bit of chance keeps free for
    /// all matches from always going the same way.
    /// </summary>
    private int? ChooseEnemy()
    {
        int? best = null;
        int bestScore = int.MaxValue;
        List<TilePoint> bases = [situation.Base, .. situation.Allies().Select(ally => situation.StartOf(ally.Seat)).OfType<TilePoint>()];
        int size = situation.World.Width + situation.World.Height;
        foreach (Player enemy in situation.Enemies())
        {
            int score = situation.Memory.Random.Next(size / 8);
            score += PlaceOf(enemy.Seat) is { } place ? bases.Sum(home => Situation.Distance(home, place)) / bases.Count : size;
            score -= Math.Min(size / 4, _memory.Grudge[enemy.Seat] / 100);
            score -= situation.Allies().Any(ally => HasTroopsAt(ally.Seat, enemy.Seat)) ? size / 2 : 0;
            if (score < bestScore)
            {
                best = enemy.Seat;
                bestScore = score;
            }
        }
        return best;
    }

    // ---- The raid ----

    private void RunRaid()
    {
        if (_raid.Count == 0)
        {
            StartRaid();
            return;
        }
        if (situation.Tick >= _memory.RaidEndTick)
        {
            orders.Send(CommandType.Move, _raid, new SitePlanner(situation).Front());
            _home.AddRange(_raid);
            _raid.Clear();
            Remember();
            return;
        }
        TilePoint here = CenterOf(_raid);
        Unit? prey = situation.EnemyUnits
            .Where(enemy => enemy.Def.IsHarvester && !enemy.IsCarried)
            .MinBy(enemy => Situation.Distance(here, situation.TileOf(enemy)));
        if (prey is not null)
        {
            orders.Send(CommandType.Attack, [.. _raid.Where(unit => unit.Order != UnitOrder.Attack || unit.OrderTarget != prey.Id)], target: prey.Id);
            return;
        }
        if (_memory.RaidCell < 0 || Situation.Distance(here, situation.TileOf(_memory.RaidCell)) <= 3 || _raid.All(unit => unit.Order == UnitOrder.Idle))
        {
            _memory.RaidCell = HuntingGround();
            orders.Send(CommandType.Move, _raid, situation.TileOf(_memory.RaidCell));
        }
    }

    private void StartRaid()
    {
        if (situation.Tick < Math.Max(_memory.NextRaidTick, _profile.FirstWaveTick * 2 / 3) || situation.Threats.Count > 0)
        {
            return;
        }
        List<Unit> fast = [.. _home.Where(unit => unit.Def.IsVehicle && unit.Def.Speed >= RaiderSpeed).Take(_profile.RaidSize)];
        if (fast.Count < _profile.RaidSize)
        {
            return;
        }
        _raid.AddRange(fast);
        _home.RemoveAll(fast.Contains);
        Remember();
        _memory.RaidCell = HuntingGround();
        _memory.RaidEndTick = situation.Tick + RaidTicks;
        _memory.NextRaidTick = situation.Tick + _profile.RaidInterval;
        orders.Send(CommandType.Move, _raid, situation.TileOf(_memory.RaidCell));
    }

    /// <summary>Where a harvester was last seen, or one of the known fields closest to an enemy.</summary>
    private int HuntingGround()
    {
        if (_memory.LastHarvesterCell >= 0)
        {
            return _memory.LastHarvesterCell;
        }
        List<TilePoint> places = [.. situation.Enemies().Select(enemy => PlaceOf(enemy.Seat)).OfType<TilePoint>()];
        if (places.Count == 0)
        {
            return situation.CellOf(situation.RandomSearchTile());
        }
        TilePoint place = places[_memory.Random.Next(places.Count)];
        TilePoint field = new SitePlanner(situation).NearestCrystal(place) ?? place;
        // Crystal this close to home is ours: the enemy's field has not been found yet.
        return situation.CellOf(Situation.Distance(field, situation.Base) < Situation.Distance(field, place) ? place : field);
    }
}
