using Sandbreaker.Simulation.Core;

namespace Sandbreaker.Simulation.Scenario;

public enum ObjectiveStatus { Open, Done, Failed }

public sealed class ObjectiveState
{
    public ObjectiveStatus Status;

    /// <summary>Credits, units or ticks so far, towards the Amount of the objective.</summary>
    public int Progress;

    public void Sync(StateSync s)
    {
        s.Enum(ref Status);
        s.Int(ref Progress);
    }
}

/// <summary>Entities that a mission file gave the same tag, by id. The ids stay when the entities are gone.</summary>
public sealed class TagState
{
    public string Tag = "";
    public List<int> Ids = [];

    public void Sync(StateSync s)
    {
        s.String(ref Tag);
        s.IntList(Ids);
    }
}

/// <summary>Counts the losses of one kind of unit or building of one seat.</summary>
public sealed class LossCounter
{
    public int Seat;
    public bool IsBuilding;
    public int TypeIndex;
    public List<int> Alive = [];
    public int Lost;

    public void Sync(StateSync s)
    {
        s.Int(ref Seat);
        s.Bool(ref IsBuilding);
        s.Int(ref TypeIndex);
        s.IntList(Alive);
        s.Int(ref Lost);
    }
}

/// <summary>The part of the match state that belongs to a campaign mission. Empty in a skirmish.</summary>
public sealed class ScenarioState
{
    public List<ObjectiveState> Objectives = [];
    public List<TagState> Tags = [];
    public List<LossCounter> Losses = [];

    /// <summary>1 for each trigger that has fired.</summary>
    public List<int> Fired = [];

    /// <summary>Waves sent so far, per wave list.</summary>
    public List<int> WavesSent = [];

    /// <summary>Tick when a relief harvester arrives per seat, or 0.</summary>
    public List<int> ReliefTick = [];

    /// <summary>1 for seats that only guard.</summary>
    public List<int> Passive = [];

    /// <summary>1 for seats that have had a base. Only they can be eliminated, and not when they are passive.</summary>
    public List<int> HasHadBase = [];
    public List<int> PalaceLocked = [];

    /// <summary>True for seats that the computer opponent must leave alone.</summary>
    public bool IsPassive(int seat) => seat < Passive.Count && (Passive[seat] != 0 || HasHadBase[seat] == 0);

    /// <summary>Ids of everything with the tag or a tag below it: "turret" also finds "turret/1".</summary>
    public IEnumerable<int> TagIds(string tag) =>
        Tags.Where(item => item.Tag == tag || item.Tag.StartsWith(tag + "/", StringComparison.Ordinal)).SelectMany(item => item.Ids);

    /// <summary>Takes a unit that left the map out of the counts, so that it does not pass for a loss.</summary>
    public void Forget(int id)
    {
        Tags.ForEach(tag => tag.Ids.Remove(id));
        Losses.ForEach(counter => counter.Alive.Remove(id));
    }

    public void Sync(StateSync s)
    {
        s.ObjectList(Objectives, () => new ObjectiveState(), (item, sync) => item.Sync(sync));
        s.ObjectList(Tags, () => new TagState(), (item, sync) => item.Sync(sync));
        s.ObjectList(Losses, () => new LossCounter(), (item, sync) => item.Sync(sync));
        s.IntList(Fired);
        s.IntList(WavesSent);
        s.IntList(ReliefTick);
        s.IntList(Passive);
        s.IntList(HasHadBase);
        s.IntList(PalaceLocked);
    }
}
