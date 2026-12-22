using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>
/// Moves units from tile to tile. A vehicle fills a tile, infantry share one in four slots. While
/// moving, a unit holds both the tile it leaves and the one it enters, so units never overlap.
/// </summary>
internal sealed class MovementSystem(Simulation sim)
{
    private const int SlotsPerCell = 4;
    private const int SlotOffset = 230;
    private const int GroupSize = 8;
    private const int FlowHandoverTiles = 6;
    private const int SearchBudget = 12000;
    private const int RepathAfter = 12;
    private const int LeaveFlowAfter = 48;
    private const int GiveUpAfter = 240;
    private const int CrowdTiles = 8;
    private const int LeaveTrenchAfter = 60;
    private const int TrenchSearchTiles = 60;

    private World World => sim.World;
    private Pathfinder _paths = null!;

    // Derived from the units: who holds each tile.
    private int[] _vehicleAt = [];
    private int[] _infantryAt = [];

    /// <summary>How far from its landing place a helicopter starts to brake.</summary>
    private const int HoverTiles = 5;
    private int _budget;

    public Pathfinder Paths => _paths;

    /// <summary>Recreates everything derived. Call after setup and after loading.</summary>
    public void Rebuild()
    {
        _paths = new Pathfinder(World, sim.Data.Rules.TerrainSpeedPercent);
        _vehicleAt = new int[World.CellCount];
        _infantryAt = new int[World.CellCount * SlotsPerCell];
        foreach (Unit unit in World.Units)
        {
            if (unit.IsCarried || unit.Def.IsAircraft)
            {
                continue;
            }
            Occupy(unit, unit.Cell, unit.SubCell);
            if (unit.NextCell >= 0)
            {
                Occupy(unit, unit.NextCell, unit.NextSubCell);
            }
        }
    }

    public void TerrainChanged() => _paths.Invalidate();

    public bool CanEverEnter(UnitDef def, int x, int y) =>
        World.InBounds(x, y) && (def.IsAircraft || _paths.IsOpen(Pathfinder.ClassOf(def), World.CellOf(x, y)));

    // ---- Occupancy

    private void Occupy(Unit unit, int cell, int slot)
    {
        if (unit.Def.IsInfantry)
        {
            _infantryAt[cell * SlotsPerCell + slot] = unit.Id;
        }
        else
        {
            _vehicleAt[cell] = unit.Id;
        }
    }

    private void Vacate(Unit unit, int cell, int slot)
    {
        if (unit.Def.IsInfantry)
        {
            int index = cell * SlotsPerCell + slot;
            if (_infantryAt[index] == unit.Id)
            {
                _infantryAt[index] = 0;
            }
        }
        else if (_vehicleAt[cell] == unit.Id)
        {
            _vehicleAt[cell] = 0;
        }
    }

    /// <summary>Frees the tiles of a unit that dies or is lifted.</summary>
    public void Release(Unit unit)
    {
        if (unit.Def.IsAircraft || unit.IsCarried)
        {
            return;
        }
        Vacate(unit, unit.Cell, unit.SubCell);
        if (unit.NextCell >= 0)
        {
            Vacate(unit, unit.NextCell, unit.NextSubCell);
        }
    }

    public Unit? VehicleAt(int cell) => _vehicleAt[cell] == 0 ? null : World.FindUnit(_vehicleAt[cell]);

    public bool HasGroundUnit(int cell)
    {
        if (_vehicleAt[cell] != 0)
        {
            return true;
        }
        for (int slot = 0; slot < SlotsPerCell; slot++)
        {
            if (_infantryAt[cell * SlotsPerCell + slot] != 0)
            {
                return true;
            }
        }
        return false;
    }

    private int FreeSlot(int cell, int preferred)
    {
        for (int i = 0; i < SlotsPerCell; i++)
        {
            int slot = (preferred + i) % SlotsPerCell;
            if (_infantryAt[cell * SlotsPerCell + slot] == 0)
            {
                return slot;
            }
        }
        return -1;
    }

    /// <summary>True when the unit type fits on the tile right now.</summary>
    private bool HasRoom(UnitDef def, int seat, int cell)
    {
        if (_vehicleAt[cell] != 0)
        {
            return false;
        }
        if (def.IsInfantry)
        {
            return FreeSlot(cell, 0) >= 0;
        }
        for (int slot = 0; slot < SlotsPerCell; slot++)
        {
            int id = _infantryAt[cell * SlotsPerCell + slot];
            if (id == 0)
            {
                continue;
            }
            Unit? infantry = World.FindUnit(id);
            if (infantry is { IsDead: false } && !(def.CanCrush && infantry.Def.Crushable && !World.AreAllies(seat, infantry.Owner)
                && !sim.Trenches.Shelters(infantry)))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>True when the unit type can stand on the tile without pushing anyone, new units included.</summary>
    public bool IsFree(UnitDef def, int cell, int connectedTo = -1)
    {
        int kind = Pathfinder.ClassOf(def);
        return _paths.IsOpen(kind, cell) && (!HasGroundUnit(cell) || (!def.IsVehicle && HasRoom(def, 0, cell)))
            && (connectedTo < 0 || _paths.AreConnected(kind, connectedTo, cell));
    }

    /// <summary>The closest tile with room for the unit type, or -1.</summary>
    public int FindFreeCell(UnitDef def, int near, int maxRadius, int connectedTo = -1)
    {
        for (int radius = 0; radius <= maxRadius; radius++)
        {
            int best = -1;
            long bestDistance = long.MaxValue;
            foreach (int cell in _paths.Ring(near, radius))
            {
                if (!IsFree(def, cell, connectedTo))
                {
                    continue;
                }
                long distance = _paths.CellDistanceSquared(cell, near);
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

    /// <summary>The closest tile that no other aircraft hangs over or is heading for.</summary>
    public int FindFreeAir(int near)
    {
        for (int radius = 0; radius < Math.Max(World.Width, World.Height); radius++)
        {
            foreach (int cell in _paths.Ring(near, radius))
            {
                if (!World.Units.Any(unit => unit.Def.IsAircraft && !unit.IsDead && (unit.Cell == cell || unit.GoalCell == cell)))
                {
                    return cell;
                }
            }
        }
        return near;
    }

    /// <summary>Puts a unit on a tile at once.</summary>
    public void PlaceAt(Unit unit, int cell)
    {
        unit.Cell = cell;
        unit.NextCell = -1;
        if (!unit.Def.IsAircraft)
        {
            unit.SubCell = unit.Def.IsInfantry ? Math.Max(0, FreeSlot(cell, 0)) : 0;
            Occupy(unit, cell, unit.SubCell);
        }
        (unit.X, unit.Y) = StandPoint(unit, cell, unit.SubCell);
    }

    private (int X, int Y) StandPoint(Unit unit, int cell, int slot)
    {
        int x = World.CellX(cell) * WorldMath.TileSize + WorldMath.HalfTile;
        int y = World.CellY(cell) * WorldMath.TileSize + WorldMath.HalfTile;
        if (unit.Def.IsInfantry)
        {
            x += (slot & 1) == 0 ? -SlotOffset : SlotOffset;
            y += (slot & 2) == 0 ? -SlotOffset : SlotOffset;
        }
        return (x, y);
    }

    // ---- Orders

    /// <summary>Starts moving to the reachable tile closest to <paramref name="cell"/>.</summary>
    public void SetGoal(Unit unit, int cell, int flowGoal = -1)
    {
        if (!unit.Def.IsAircraft)
        {
            cell = _paths.NearestReachable(Pathfinder.ClassOf(unit.Def), unit.NextCell >= 0 ? unit.NextCell : unit.Cell, cell);
        }
        if (unit.GoalCell == cell && unit.FlowGoal == flowGoal)
        {
            return;
        }
        unit.GoalCell = cell;
        unit.FlowGoal = flowGoal;
        unit.Path.Clear();
        unit.BlockedTicks = 0;
        unit.RepathDelay = 0;
    }

    /// <summary>Stops at the next tile centre.</summary>
    public static void Halt(Unit unit)
    {
        unit.GoalCell = -1;
        unit.FlowGoal = -1;
        unit.Path.Clear();
        unit.BlockedTicks = 0;
    }

    /// <summary>
    /// A ring starting on the side the units come from. In plain order every half-filled ring would lie
    /// above its centre, which helps whoever attacks upwards.
    /// </summary>
    private IEnumerable<int> RingTowards(int center, int radius, int from) =>
        _paths.Ring(center, radius).OrderBy(cell => _paths.CellDistanceSquared(cell, from));

    /// <summary>Gives every unit of a group its own tile around the target.</summary>
    public void OrderGroup(List<Unit> units, int target, UnitOrder order)
    {
        var sorted = units.OrderBy(unit => _paths.CellDistanceSquared(unit.Cell, target)).ThenBy(unit => unit.Id).ToList();
        for (int kind = 0; kind < 2; kind++)
        {
            List<Unit> group = [.. sorted.Where(unit => !unit.Def.IsAircraft && Pathfinder.ClassOf(unit.Def) == kind)];
            if (group.Count == 0)
            {
                continue;
            }
            int center = _paths.NearestReachable(kind, group[0].Cell, target);
            int flow = group.Count >= GroupSize ? center : -1;
            int perCell = kind == 0 ? SlotsPerCell : 1;
            int index = 0;
            if (kind == 0 && sim.Trenches.IsTrench(center))
            {
                index = FillTrench(group, center, (unit, cell) => Order(unit, cell, flow));
            }
            for (int radius = 0; index < group.Count && radius < 40; radius++)
            {
                foreach (int cell in RingTowards(center, radius, group[0].Cell))
                {
                    if (!_paths.AreConnected(kind, center, cell) || sim.Trenches.IsTrench(cell))
                    {
                        continue;
                    }
                    for (int i = 0; i < perCell && index < group.Count; i++)
                    {
                        Order(group[index++], cell, flow);
                    }
                }
            }
        }
        // Armed aircraft spread out, or a whole group would hang in one spot. Skylifts work alone.
        Unit[] squadron = [.. sorted.Where(unit => unit.Def.IsAircraft && unit.Def.WeaponDef is not null)];
        int placed = 0;
        for (int radius = 0; placed < squadron.Length; radius++)
        {
            foreach (int cell in RingTowards(target, radius, squadron[0].Cell))
            {
                if (placed < squadron.Length)
                {
                    Order(squadron[placed++], cell, -1);
                }
            }
        }
        foreach (Unit unit in sorted)
        {
            if (unit.Def.IsAircraft && unit.Def.WeaponDef is null)
            {
                Order(unit, target, -1);
            }
        }

        void Order(Unit unit, int cell, int flow)
        {
            unit.Order = order;
            unit.OrderCell = cell;
            unit.OrderTarget = 0;
            unit.OrderFlow = flow;
            SetGoal(unit, cell, flow);
        }
    }

    /// <summary>
    /// Spreads soldiers evenly along the trench around a tile, where others leave room. Returns how
    /// many got a place.
    /// </summary>
    private int FillTrench(List<Unit> group, int center, Action<Unit, int> order)
    {
        var members = group.Select(unit => unit.Id).ToHashSet();
        List<int> cells = [.. sim.Trenches.Connected(center, TrenchSearchTiles).Where(cell => _paths.AreConnected(0, center, cell))];
        int[] taken = [.. cells.Select(cell => Enumerable.Range(cell * SlotsPerCell, SlotsPerCell)
            .Count(slot => _infantryAt[slot] != 0 && !members.Contains(_infantryAt[slot])))];
        int placed = 0;
        for (int crowd = 0; crowd < SlotsPerCell; crowd++)
        {
            for (int i = 0; i < cells.Count && placed < group.Count; i++)
            {
                if (taken[i] == crowd && VehicleAt(cells[i]) is null)
                {
                    order(group[placed++], cells[i]);
                    taken[i]++;
                }
            }
        }
        return placed;
    }

    // ---- Update

    public void Update()
    {
        _budget = SearchBudget;
        foreach (Unit unit in World.Units)
        {
            unit.PreviousX = unit.X;
            unit.PreviousY = unit.Y;
            if (unit.IsDead || unit.IsCarried)
            {
                continue;
            }
            if (unit.Def.IsAircraft)
            {
                Fly(unit);
            }
            else
            {
                Drive(unit);
            }
        }
    }

    private int SpeedOf(Unit unit)
    {
        int speed = WorldMath.Percent(unit.Def.Speed, World.Players[unit.TrueOwner].Faction.SpeedPercent);
        if (!unit.Def.IsAircraft)
        {
            TerrainSpeedRules rules = sim.Data.Rules.TerrainSpeedPercent;
            TerrainSpeeds table = unit.Def.IsInfantry ? rules.Infantry : rules.Vehicle;
            speed = WorldMath.Percent(speed, table.For(World.Terrain[unit.Cell]));
        }
        return Math.Max(1, speed);
    }

    /// <summary>An aircraft brakes on the way to its landing place, and gathers speed on the way from it.</summary>
    private int LandingSpeed(Unit unit, int speed)
    {
        if (unit.Order is not (UnitOrder.Land or UnitOrder.Leave))
        {
            return speed;
        }
        int x = World.CellX(unit.OrderCell) * WorldMath.TileSize + WorldMath.HalfTile;
        int y = World.CellY(unit.OrderCell) * WorldMath.TileSize + WorldMath.HalfTile;
        int brakingDistance = Math.Max(HoverTiles, unit.Def.LandingRun) * WorldMath.TileSize;
        int away = Math.Min(WorldMath.Distance(unit.X, unit.Y, x, y), brakingDistance);
        return Math.Max(speed / 5, (int)((long)speed * away / brakingDistance));
    }

    private void Fly(Unit unit)
    {
        if (unit.GoalCell < 0)
        {
            return;
        }
        int x = World.CellX(unit.GoalCell) * WorldMath.TileSize + WorldMath.HalfTile;
        int y = World.CellY(unit.GoalCell) * WorldMath.TileSize + WorldMath.HalfTile;
        int distance = WorldMath.Distance(unit.X, unit.Y, x, y);
        int speed = LandingSpeed(unit, SpeedOf(unit));
        if (distance <= speed)
        {
            (unit.X, unit.Y) = (x, y);
            unit.Cell = unit.GoalCell;
            Arrive(unit);
            return;
        }
        int heading = WorldMath.AngleOf(x - unit.X, y - unit.Y);
        unit.Facing = WorldMath.TurnTowards(unit.Facing, heading, unit.Def.TurnRate);
        unit.X += (int)((long)(x - unit.X) * speed / distance);
        unit.Y += (int)((long)(y - unit.Y) * speed / distance);
        unit.Cell = World.CellAtWorld(unit.X, unit.Y);
    }

    private void Drive(Unit unit)
    {
        int movement = SpeedOf(unit);
        // Passing a tile centre must not cost the rest of the tick, or movement would stutter.
        for (int i = 0; i < 3 && movement > 0; i++)
        {
            if (unit.NextCell < 0 && !TryStartStep(unit))
            {
                return;
            }
            (int x, int y) = StandPoint(unit, unit.NextCell, unit.NextSubCell);
            int heading = WorldMath.AngleOf(x - unit.X, y - unit.Y);
            if (i == 0)
            {
                unit.Facing = WorldMath.TurnTowards(unit.Facing, heading, unit.Def.TurnRate);
            }
            if (unit.Def.IsVehicle && Math.Abs(WorldMath.AngleDelta(unit.Facing, heading)) > 96)
            {
                return;
            }
            int distance = WorldMath.Distance(unit.X, unit.Y, x, y);
            if (distance > movement)
            {
                unit.X += (int)((long)(x - unit.X) * movement / distance);
                unit.Y += (int)((long)(y - unit.Y) * movement / distance);
                return;
            }
            movement -= distance;
            (unit.X, unit.Y) = (x, y);
            Vacate(unit, unit.Cell, unit.SubCell);
            unit.Cell = unit.NextCell;
            unit.SubCell = unit.NextSubCell;
            unit.NextCell = -1;
            if (unit.Cell == unit.GoalCell)
            {
                Arrive(unit);
                return;
            }
        }
    }

    /// <summary>Ends a retaliation. The unit walks back, and fights what it meets on the way.</summary>
    public static void ReturnToGuard(Unit unit)
    {
        Halt(unit);
        unit.OrderTarget = 0;
        unit.OrderCell = unit.GuardCell;
    }

    public static void Arrive(Unit unit)
    {
        if (unit.IsRetaliating)
        {
            ReturnToGuard(unit);
            return;
        }
        Halt(unit);
        if (unit.Order is UnitOrder.Move or UnitOrder.AttackMove)
        {
            unit.Order = UnitOrder.Idle;
            unit.GuardCell = unit.Cell;
        }
    }

    /// <summary>Picks and reserves the next tile. Returns false when the unit stands still this tick.</summary>
    private bool TryStartStep(Unit unit)
    {
        if (unit.GoalCell < 0)
        {
            return false;
        }
        if (unit.Cell == unit.GoalCell)
        {
            Arrive(unit);
            return false;
        }
        int next = unit.FlowGoal >= 0 ? NextFromFlow(unit) : NextFromPath(unit);
        if (next < 0)
        {
            return false;
        }
        int kind = Pathfinder.ClassOf(unit.Def);
        if (!_paths.CanStep(kind, unit.Cell, next))
        {
            // A building appeared on the way.
            int goal = unit.GoalCell;
            unit.Path.Clear();
            unit.GoalCell = _paths.NearestReachable(kind, unit.Cell, goal);
            return false;
        }
        if (!HasRoom(unit.Def, unit.Owner, next))
        {
            WaitFor(unit, next);
            return false;
        }

        unit.BlockedTicks = 0;
        if (unit.FlowGoal < 0)
        {
            unit.Path.RemoveAt(unit.Path.Count - 1);
        }
        if (unit.Def.CanCrush)
        {
            CrushInfantry(unit, next);
        }
        unit.NextCell = next;
        unit.NextSubCell = unit.Def.IsInfantry ? FreeSlot(next, unit.SubCell) : 0;
        Occupy(unit, next, unit.NextSubCell);
        return true;
    }

    private int NextFromPath(Unit unit)
    {
        if (unit.Path.Count == 0)
        {
            if (unit.RepathDelay > 0)
            {
                unit.RepathDelay--;
                return -1;
            }
            if (_budget <= 0)
            {
                return -1;
            }
            _budget -= _paths.FindPath(Pathfinder.ClassOf(unit.Def), unit.Cell, unit.GoalCell, unit.Path,
                cell => IsStandingUnitAt(cell, unit));
            if (unit.Path.Count == 0)
            {
                unit.GoalCell = _paths.NearestReachable(Pathfinder.ClassOf(unit.Def), unit.Cell, unit.GoalCell);
                unit.RepathDelay = 10;
                return -1;
            }
        }
        return unit.Path[^1];
    }

    private bool IsStandingUnitAt(int cell, Unit self)
    {
        Unit? vehicle = VehicleAt(cell);
        if (vehicle is not null)
        {
            return vehicle != self && vehicle.NextCell < 0;
        }
        return self.Def.IsVehicle ? !HasRoom(self.Def, self.Owner, cell) : FreeSlot(cell, 0) < 0;
    }

    private int NextFromFlow(Unit unit)
    {
        if (_paths.CellDistanceSquared(unit.Cell, unit.FlowGoal) <= FlowHandoverTiles * FlowHandoverTiles)
        {
            unit.FlowGoal = -1;
            unit.Path.Clear();
            return NextFromPath(unit);
        }
        int kind = Pathfinder.ClassOf(unit.Def);
        int[] field = _paths.FlowField(kind, unit.FlowGoal);
        int x = World.CellX(unit.Cell), y = World.CellY(unit.Cell);
        int best = -1, bestBlocked = -1;
        int bestCost = field[unit.Cell], bestBlockedCost = field[unit.Cell];
        for (int direction = 0; direction < 8; direction++)
        {
            int nx = x + Pathfinder.StepX[direction], ny = y + Pathfinder.StepY[direction];
            if (!World.InBounds(nx, ny))
            {
                continue;
            }
            int cell = World.CellOf(nx, ny);
            if (field[cell] >= bestCost && field[cell] >= bestBlockedCost || !_paths.CanStep(kind, unit.Cell, cell))
            {
                continue;
            }
            if (HasRoom(unit.Def, unit.Owner, cell))
            {
                if (field[cell] < bestCost)
                {
                    bestCost = field[cell];
                    best = cell;
                }
            }
            else if (field[cell] < bestBlockedCost)
            {
                bestBlockedCost = field[cell];
                bestBlocked = cell;
            }
        }
        if (best < 0 && bestBlocked < 0)
        {
            unit.FlowGoal = -1;
            unit.Path.Clear();
        }
        return best >= 0 ? best : bestBlocked;
    }

    private void WaitFor(Unit unit, int cell)
    {
        unit.BlockedTicks++;
        Unit? blocker = VehicleAt(cell) ?? FirstInfantryAt(cell);
        Unit? atGoal = VehicleAt(unit.GoalCell) ?? FirstInfantryAt(unit.GoalCell);
        bool goalIsTaken = atGoal is { NextCell: < 0, GoalCell: < 0 } && !HasRoom(unit.Def, unit.Owner, unit.GoalCell)
            && _paths.CellDistanceSquared(unit.Cell, unit.GoalCell) <= 4;
        if (goalIsTaken && unit.BlockedTicks > 6
            && unit.Order is (UnitOrder.Move or UnitOrder.AttackMove or UnitOrder.Idle))
        {
            Arrive(unit);
            return;
        }
        // Soldiers in a trench only move for someone who has found no other way.
        int askAfter = blocker is not null && sim.Trenches.Shelters(blocker) ? LeaveTrenchAfter : 3;
        if (unit.BlockedTicks == askAfter && blocker is not null && blocker.Owner == unit.Owner
            && blocker.Order == UnitOrder.Idle && blocker.GoalCell < 0 && blocker.NextCell < 0)
        {
            StepAside(blocker, unit);
        }
        int patience = unit.FlowGoal >= 0 ? LeaveFlowAfter : RepathAfter;
        if (unit.BlockedTicks % patience == patience - 1 - unit.Id % 4)
        {
            unit.FlowGoal = -1;
            unit.Path.Clear();
        }
        // Close to the goal the crowd has simply filled up. Further away it is a queue that will move.
        bool isClose = _paths.CellDistanceSquared(unit.Cell, unit.GoalCell) <= CrowdTiles * CrowdTiles;
        if (unit.BlockedTicks > (isClose ? GiveUpAfter : GiveUpAfter * 6) && unit.Order is (UnitOrder.Move or UnitOrder.AttackMove))
        {
            Arrive(unit);
        }
    }

    private Unit? FirstInfantryAt(int cell)
    {
        for (int slot = 0; slot < SlotsPerCell; slot++)
        {
            int id = _infantryAt[cell * SlotsPerCell + slot];
            if (id != 0)
            {
                return World.FindUnit(id);
            }
        }
        return null;
    }

    private void StepAside(Unit blocker, Unit passing)
    {
        int kind = Pathfinder.ClassOf(blocker.Def);
        int x = World.CellX(blocker.Cell), y = World.CellY(blocker.Cell);
        int best = -1;
        long bestDistance = -1;
        for (int direction = 0; direction < 8; direction++)
        {
            int nx = x + Pathfinder.StepX[direction], ny = y + Pathfinder.StepY[direction];
            if (!World.InBounds(nx, ny))
            {
                continue;
            }
            int cell = World.CellOf(nx, ny);
            if (cell == passing.Cell || passing.Path.Contains(cell) || !_paths.CanStep(kind, blocker.Cell, cell)
                || !HasRoom(blocker.Def, blocker.Owner, cell))
            {
                continue;
            }
            long distance = _paths.CellDistanceSquared(cell, passing.Cell);
            if (distance > bestDistance)
            {
                bestDistance = distance;
                best = cell;
            }
        }
        if (best >= 0)
        {
            SetGoal(blocker, best);
        }
    }

    /// <summary>Asks a player's idle units to leave an area.</summary>
    public void ClearArea(int seat, int tileX, int tileY, int width, int height, Unit except)
    {
        foreach (Unit unit in World.Units)
        {
            int x = World.CellX(unit.Cell), y = World.CellY(unit.Cell);
            if (unit == except || unit.Owner != seat || unit.Def.IsAircraft || unit.IsCarried || unit.GoalCell >= 0
                || x < tileX || y < tileY || x >= tileX + width || y >= tileY + height)
            {
                continue;
            }
            int center = World.CellOf(Math.Clamp(tileX + width / 2, 0, World.Width - 1), Math.Clamp(tileY + height / 2, 0, World.Height - 1));
            int kind = Pathfinder.ClassOf(unit.Def);
            for (int radius = Math.Max(width, height) / 2 + 1; radius < 8 && unit.GoalCell < 0; radius++)
            {
                foreach (int cell in RingTowards(center, radius, unit.Cell))
                {
                    if (_paths.AreConnected(kind, unit.Cell, cell) && HasRoom(unit.Def, seat, cell)
                        && !World.Units.Any(other => other.GoalCell == cell))
                    {
                        SetGoal(unit, cell);
                        break;
                    }
                }
            }
        }
    }

    private void CrushInfantry(Unit crusher, int cell)
    {
        for (int slot = 0; slot < SlotsPerCell; slot++)
        {
            int id = _infantryAt[cell * SlotsPerCell + slot];
            if (id == 0 || World.FindUnit(id) is not { IsDead: false } victim)
            {
                continue;
            }
            sim.Raise(SimEventType.UnitCrushed, victim.Owner, victim.Id, victim.TypeIndex, victim.X, victim.Y);
            sim.Combat.Kill(victim, crusher.Owner);
        }
    }
}
