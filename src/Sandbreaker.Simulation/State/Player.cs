using Sandbreaker.Simulation.Ai;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Simulation.State;

/// <summary>One production line. Each kind of factory has its own, and so have buildings.</summary>
public sealed class ProductionQueue
{
    /// <summary>Building definition index of the producer (fabrication hub for buildings).</summary>
    public int ProducerIndex;

    /// <summary>Definition indexes, first one in progress.</summary>
    public List<int> Items = [];

    /// <summary>Work done on the first item, in hundredths of a tick.</summary>
    public int Progress;
    /// <summary>Credits already paid for the first item.</summary>
    public int Paid;
    /// <summary>The first item is a finished building waiting to be placed, or a unit waiting for a free exit.</summary>
    public bool Ready;
    /// <summary>Waiting for credits.</summary>
    public bool Starved;

    public void Sync(StateSync s)
    {
        s.Int(ref ProducerIndex);
        s.IntList(Items);
        s.Int(ref Progress);
        s.Int(ref Paid);
        s.Bool(ref Ready);
        s.Bool(ref Starved);
    }
}

public sealed class Delivery
{
    public int UnitType;
    public int ArrivalTick;

    public void Sync(StateSync s)
    {
        s.Int(ref UnitType);
        s.Int(ref ArrivalTick);
    }
}

/// <summary>One point on the timeline shown after the match.</summary>
public sealed class StatSample
{
    public int Tick;
    public int Credits;
    public int Harvested;
    public int UnitValue;
    public int BuildingCount;

    public void Sync(StateSync s)
    {
        s.Int(ref Tick);
        s.Int(ref Credits);
        s.Int(ref Harvested);
        s.Int(ref UnitValue);
        s.Int(ref BuildingCount);
    }
}

public sealed class PlayerStats
{
    public int CreditsHarvested;
    public int CreditsSpent;
    public int UnitsBuilt;
    public int UnitsLost;
    public int UnitsKilled;
    public int BuildingsBuilt;
    public int BuildingsLost;
    public int BuildingsDestroyed;
    public List<StatSample> Timeline = [];

    public void Sync(StateSync s)
    {
        s.Int(ref CreditsHarvested);
        s.Int(ref CreditsSpent);
        s.Int(ref UnitsBuilt);
        s.Int(ref UnitsLost);
        s.Int(ref UnitsKilled);
        s.Int(ref BuildingsBuilt);
        s.Int(ref BuildingsLost);
        s.Int(ref BuildingsDestroyed);
        s.ObjectList(Timeline, () => new StatSample(), (item, sync) => item.Sync(sync));
    }
}

public sealed class Player
{
    public const byte Unexplored = 0;
    public const byte Explored = 1;
    public const byte Visible = 2;

    public int Seat;
    public Controller Controller;
    public string Name = "";
    public int FactionIndex;
    public int Team;
    public int Color;
    public bool Eliminated;
    public int PausesLeft = 3;

    /// <summary>Starting money and refunds. Not limited by storage.</summary>
    public int Cash;
    /// <summary>Harvested credits, limited by <see cref="StorageCapacity"/>.</summary>
    public int Stored;
    public int StorageCapacity;
    public int PowerProduced;
    public int PowerUsed;

    /// <summary>Finished, owned buildings per building definition index.</summary>
    public int[] BuildingCounts = [];

    /// <summary>One queue per producer type, in building definition order.</summary>
    public List<ProductionQueue> Queues = [];
    public List<Delivery> Deliveries = [];
    public int PalaceCharge;

    /// <summary>When the next free units arrive, for factions that get any.</summary>
    public int ReinforcementTick;
    /// <summary>What is on its way: an index in <see cref="ReinforcementRules.Packages"/>, or -1 before it is announced.</summary>
    public int ReinforcementPackage = -1;

    /// <summary>One byte per tile: unexplored, explored or visible. Shared with allies.</summary>
    public byte[] Vision = [];

    /// <summary>Campaign limits. Empty lists mean that everything is allowed.</summary>
    public List<int> AllowedUnits = [];
    public List<int> AllowedBuildings = [];

    public PlayerStats Stats = new();
    public AiMemory Ai = new();

    /// <summary>Last tick each alert was raised, to avoid repeating it.</summary>
    public int LastBaseAlert = -10000;
    public int LastHarvesterAlert = -10000;
    public bool WasLowPower;

    public FactionDef Faction { get; private set; } = null!;
    public int Credits => Cash + Stored;
    public bool LowPower => PowerUsed > PowerProduced;
    public bool IsActive => Controller != Controller.Empty;
    public bool IsAlive => IsActive && !Eliminated;
    public bool IsAi => Controller >= Controller.AiEasy;

    internal void Bind(GameData data)
    {
        if ((uint)FactionIndex >= (uint)data.Factions.Count)
        {
            throw new InvalidDataException("Unknown faction.");
        }
        Faction = data.Factions[FactionIndex];
        if (BuildingCounts.Length != data.Buildings.Count)
        {
            BuildingCounts = new int[data.Buildings.Count];
        }
    }

    public void Sync(StateSync s)
    {
        s.Int(ref Seat);
        s.Enum(ref Controller);
        s.String(ref Name);
        s.Int(ref FactionIndex);
        s.Int(ref Team);
        s.Int(ref Color);
        s.Bool(ref Eliminated);
        s.Int(ref PausesLeft);
        s.Int(ref Cash);
        s.Int(ref Stored);
        s.Int(ref StorageCapacity);
        s.Int(ref PowerProduced);
        s.Int(ref PowerUsed);
        s.IntArray(BuildingCounts);
        s.ObjectList(Queues, () => new ProductionQueue(), (item, sync) => item.Sync(sync));
        s.ObjectList(Deliveries, () => new Delivery(), (item, sync) => item.Sync(sync));
        s.Int(ref PalaceCharge);
        s.Int(ref ReinforcementTick);
        s.Int(ref ReinforcementPackage);
        s.Bytes(ref Vision);
        s.IntList(AllowedUnits);
        s.IntList(AllowedBuildings);
        Stats.Sync(s);
        Ai.Sync(s);
        s.Int(ref LastBaseAlert);
        s.Int(ref LastHarvesterAlert);
        s.Bool(ref WasLowPower);
    }
}
