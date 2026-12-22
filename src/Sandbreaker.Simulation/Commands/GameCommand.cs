using Sandbreaker.Simulation.Core;

namespace Sandbreaker.Simulation.Commands;

public enum CommandType
{
    // Unit orders. UnitIds lists the units.
    Move,
    AttackMove,
    /// <summary>TargetId is an enemy unit or building.</summary>
    Attack,
    Stop,
    /// <summary>Send harvesters to the field at X, Y.</summary>
    Harvest,
    /// <summary>Send loaded harvesters to refinery TargetId (0 = nearest).</summary>
    ReturnCargo,
    /// <summary>Send engineers into building TargetId.</summary>
    Capture,
    /// <summary>Send vehicles to repair pad TargetId (0 = nearest).</summary>
    Repair,
    /// <summary>Unfold mobile construction units where they stand.</summary>
    Deploy,
    /// <summary>Send engineers to dig a trench from the tile at X, Y to the tile with index Amount.</summary>
    Dig,

    // Production. TypeIndex is a unit or building definition index.
    QueueUnit,
    QueueBuilding,
    /// <summary>Remove one queued unit, or one building, of TypeIndex and refund it.</summary>
    CancelUnit,
    CancelBuilding,
    /// <summary>Place the finished building TypeIndex with its top left tile at X, Y.</summary>
    PlaceBuilding,
    OrderFromSpaceport,

    // Buildings. TargetId is the building.
    SellBuilding,
    ToggleRepair,
    /// <summary>X, Y is the rally tile.</summary>
    SetRally,
    SetPrimary,

    /// <summary>X, Y is the target tile for missiles.</summary>
    FirePalace,

    TogglePause,
    Surrender,

    /// <summary>Sent by the host only: a computer opponent of level Amount takes over seat TargetId.</summary>
    TakeOver,
    /// <summary>Sent by the host only: ends every pause caused by players.</summary>
    ForceResume,
}

/// <summary>
/// The only way to change a running match. Every player, human or computer, uses the same commands.
/// X and Y are tiles.
/// </summary>
public sealed class GameCommand
{
    /// <summary>Issuer for commands that only the host may give.</summary>
    public const int HostSeat = 255;
    public const int MaxUnits = 600;

    public CommandType Type;
    public int Seat;
    public List<int> UnitIds = [];
    public int X;
    public int Y;
    public int TargetId;
    public int TypeIndex;
    public int Amount;

    public void Sync(StateSync s)
    {
        s.Enum(ref Type);
        s.Int(ref Seat);
        s.IntList(UnitIds);
        s.Int(ref X);
        s.Int(ref Y);
        s.Int(ref TargetId);
        s.Int(ref TypeIndex);
        s.Int(ref Amount);
        if (UnitIds.Count > MaxUnits)
        {
            throw new InvalidDataException("Too many units in one command.");
        }
    }

    public static GameCommand Units(CommandType type, int seat, IEnumerable<int> units, int x = 0, int y = 0, int target = 0) =>
        new() { Type = type, Seat = seat, UnitIds = [.. units], X = x, Y = y, TargetId = target };

    public static GameCommand Production(CommandType type, int seat, int typeIndex, int x = 0, int y = 0) =>
        new() { Type = type, Seat = seat, TypeIndex = typeIndex, X = x, Y = y };

    public static GameCommand Building(CommandType type, int seat, int buildingId, int x = 0, int y = 0) =>
        new() { Type = type, Seat = seat, TargetId = buildingId, X = x, Y = y };

    public static GameCommand Simple(CommandType type, int seat) => new() { Type = type, Seat = seat };
}
