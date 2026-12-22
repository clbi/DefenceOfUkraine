using Sandbreaker.Simulation.Core;

namespace Sandbreaker.Simulation.Ai;

/// <summary>An enemy building as it was when last seen.</summary>
public sealed class BuildingSighting
{
    public int Id;
    public int TypeIndex;
    public int Owner;
    public int TileX;
    public int TileY;

    public void Sync(StateSync s)
    {
        s.Int(ref Id);
        s.Int(ref TypeIndex);
        s.Int(ref Owner);
        s.Int(ref TileX);
        s.Int(ref TileY);
    }
}

public enum WavePhase { None, Gathering, Assault }

/// <summary>What a computer opponent remembers between decisions. Saved and hashed with the player.</summary>
public sealed class AiMemory
{
    public int NextThinkTick;
    public bool Started;
    /// <summary>When this opponent began, which is late in the match if it took over from a human.</summary>
    public int StartTick;
    public DeterministicRandom Random = new(0);

    // What it has seen.
    public List<BuildingSighting> Buildings = [];
    /// <summary>How much of each armor type the enemies have shown, fading with time.</summary>
    public int[] ArmorSeen = new int[5];
    /// <summary>How much each seat has troubled this one, fading with time.</summary>
    public int[] Grudge = new int[4];
    public int LastHarvesterCell = -1;

    // Base.
    /// <summary>Buildings with nowhere to go, ignored until <see cref="BlockedUntil"/>.</summary>
    public List<int> BlockedTypes = [];
    public int BlockedUntil;
    public int DeployCell = -1;
    public int DeployTries;

    /// <summary>When income was lost for good, or -1.</summary>
    public int BankruptTick = -1;

    /// <summary>The unit type it saves for, or -1.</summary>
    public int NextFighter = -1;

    /// <summary>When a large attack on it was last seen, or -1.</summary>
    public int AttackedTick = -1;

    // The main attack.
    public List<int> Wave = [];
    public WavePhase WavePhase;
    public int WaveCount;
    public int NextWaveTick;
    public int WavePhaseTick;
    public int WaveStartValue;
    public int WaveSeat = -1;
    public int WaveCell = -1;
    /// <summary>Building the wave is after, or 0 when it only goes to a place.</summary>
    public int WaveBuilding;

    // The harvester hunters.
    public List<int> Raid = [];
    public int NextRaidTick;
    public int RaidEndTick;
    public int RaidCell = -1;

    /// <summary>Vehicles sent to a repair pad.</summary>
    public List<int> InRepair = [];

    public void Sync(StateSync s)
    {
        s.Int(ref NextThinkTick);
        s.Bool(ref Started);
        s.Int(ref StartTick);
        Random.Sync(s);
        s.ObjectList(Buildings, () => new BuildingSighting(), (item, sync) => item.Sync(sync));
        s.IntArray(ArmorSeen);
        s.IntArray(Grudge);
        s.Int(ref LastHarvesterCell);
        s.IntList(BlockedTypes);
        s.Int(ref BlockedUntil);
        s.Int(ref DeployCell);
        s.Int(ref DeployTries);
        s.Int(ref BankruptTick);
        s.Int(ref NextFighter);
        s.Int(ref AttackedTick);
        s.IntList(Wave);
        s.Enum(ref WavePhase);
        s.Int(ref WaveCount);
        s.Int(ref NextWaveTick);
        s.Int(ref WavePhaseTick);
        s.Int(ref WaveStartValue);
        s.Int(ref WaveSeat);
        s.Int(ref WaveCell);
        s.Int(ref WaveBuilding);
        s.IntList(Raid);
        s.Int(ref NextRaidTick);
        s.Int(ref RaidEndTick);
        s.Int(ref RaidCell);
        s.IntList(InRepair);
    }
}
