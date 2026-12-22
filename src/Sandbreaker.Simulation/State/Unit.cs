using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Simulation.State;

public enum UnitOrder { Idle, Move, AttackMove, Attack, Harvest, ReturnCargo, Capture, Repair, Transport, Deploy, Dig, Land, Leave }

public enum HarvestPhase { None, ToField, Harvesting, ToRefinery, Unloading }

public sealed class Unit
{
    public int Id;
    public int TypeIndex;
    public int Owner;

    /// <summary>Real owner while converted by gas. Same as <see cref="Owner"/> otherwise.</summary>
    public int TrueOwner;
    public int ConvertedTicks;

    public int Health;
    public int MaxHealth;

    // Position in world units (centre of the unit).
    public int X;
    public int Y;

    /// <summary>Position before the last step, for smooth drawing. Not part of the game state.</summary>
    public int PreviousX;
    public int PreviousY;

    /// <summary>Tile index the unit occupies, and the one it is entering (-1 when standing).</summary>
    public int Cell;
    public int NextCell = -1;

    /// <summary>Slot 0..3 inside the tile for infantry.</summary>
    public int SubCell;
    public int NextSubCell;

    public int Facing;
    public int TurretFacing;

    public UnitOrder Order;
    public int OrderCell = -1;
    /// <summary>What the order is about. For an attack move, the attacker the unit went after by itself, or 0.</summary>
    public int OrderTarget;
    /// <summary>Shared flow field goal of a group order, or -1.</summary>
    public int OrderFlow = -1;

    /// <summary>Tile the unit is travelling to now, or -1.</summary>
    public int GoalCell = -1;
    /// <summary>Remaining path in reverse, so the next tile is last.</summary>
    public List<int> Path = [];
    /// <summary>Goal tile of a shared flow field, or -1 when using <see cref="Path"/>.</summary>
    public int FlowGoal = -1;
    public int BlockedTicks;
    public int RepathDelay;

    public int Cooldown;
    public int AttackTarget;
    /// <summary>Tile the unit guards when idle and returns to after a chase.</summary>
    public int GuardCell = -1;

    // Harvesters.
    public int Cargo;
    public HarvestPhase HarvestPhase;
    public int HarvestCell = -1;
    public int DockId;

    // Airlift. A unit with CarrierId is in the air and cannot act. PassengerId is the harvester that hangs
    // under an aircraft. Soldiers on their way to a landing only have the CarrierId.
    public int CarrierId;
    public int PassengerId;

    public UnitDef Def { get; private set; } = null!;
    public bool IsDead => Health <= 0;
    public bool IsCarried => CarrierId != 0;

    /// <summary>Left its place by itself to answer an attack, and goes back when that is over.</summary>
    public bool IsRetaliating => Order == UnitOrder.AttackMove && OrderTarget != 0;

    /// <summary>Stands on the ground to let soldiers out. Everything that can hit a light vehicle can hit it then.</summary>
    public bool IsLanded => Order == UnitOrder.Land && GoalCell < 0;
    public bool IsInAir => Def.IsAircraft && !IsLanded;
    public ArmorType Armor => IsLanded ? ArmorType.Light : Def.Armor;

    internal void Bind(GameData data)
    {
        if ((uint)TypeIndex >= (uint)data.Units.Count)
        {
            throw new InvalidDataException("Unknown unit type.");
        }
        Def = data.Units[TypeIndex];
        PreviousX = X;
        PreviousY = Y;
    }

    public void Sync(StateSync s)
    {
        s.Int(ref Id);
        s.Int(ref TypeIndex);
        s.Int(ref Owner);
        s.Int(ref TrueOwner);
        s.Int(ref ConvertedTicks);
        s.Int(ref Health);
        s.Int(ref MaxHealth);
        s.Int(ref X);
        s.Int(ref Y);
        s.Int(ref Cell);
        s.Int(ref NextCell);
        s.Int(ref SubCell);
        s.Int(ref NextSubCell);
        s.Int(ref Facing);
        s.Int(ref TurretFacing);
        s.Enum(ref Order);
        s.Int(ref OrderCell);
        s.Int(ref OrderTarget);
        s.Int(ref OrderFlow);
        s.Int(ref GoalCell);
        s.IntList(Path);
        s.Int(ref FlowGoal);
        s.Int(ref BlockedTicks);
        s.Int(ref RepathDelay);
        s.Int(ref Cooldown);
        s.Int(ref AttackTarget);
        s.Int(ref GuardCell);
        s.Int(ref Cargo);
        s.Enum(ref HarvestPhase);
        s.Int(ref HarvestCell);
        s.Int(ref DockId);
        s.Int(ref CarrierId);
        s.Int(ref PassengerId);
    }
}
