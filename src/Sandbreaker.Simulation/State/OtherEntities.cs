using Sandbreaker.Simulation.Core;

namespace Sandbreaker.Simulation.State;

public sealed class Projectile
{
    public int Id;
    public int WeaponIndex;
    public int Owner;
    public int SourceId;
    /// <summary>Unit or building to follow, or 0 to fly to the target point.</summary>
    public int TargetId;
    public int X;
    public int Y;
    public int PreviousX;
    public int PreviousY;
    public int TargetX;
    public int TargetY;
    public int DamagePercent = 100;

    public void Sync(StateSync s)
    {
        s.Int(ref Id);
        s.Int(ref WeaponIndex);
        s.Int(ref Owner);
        s.Int(ref SourceId);
        s.Int(ref TargetId);
        s.Int(ref X);
        s.Int(ref Y);
        s.Int(ref TargetX);
        s.Int(ref TargetY);
        s.Int(ref DamagePercent);
        if (s.IsReading)
        {
            PreviousX = X;
            PreviousY = Y;
        }
    }
}

public enum SandBeastPhase { Wandering, Hunting, Surfacing, Digesting }

/// <summary>The Maw: a neutral creature under the sand.</summary>
public sealed class SandBeast
{
    public int Id;
    public int X;
    public int Y;
    public int PreviousX;
    public int PreviousY;
    public SandBeastPhase Phase;
    public int PhaseTicks;
    public int TargetId;
    public int GoalX;
    public int GoalY;

    /// <summary>The ripple shows in every phase except while it digests deep down.</summary>
    public bool IsVisible => Phase != SandBeastPhase.Digesting;

    public void Sync(StateSync s)
    {
        s.Int(ref Id);
        s.Int(ref X);
        s.Int(ref Y);
        s.Enum(ref Phase);
        s.Int(ref PhaseTicks);
        s.Int(ref TargetId);
        s.Int(ref GoalX);
        s.Int(ref GoalY);
        if (s.IsReading)
        {
            PreviousX = X;
            PreviousY = Y;
        }
    }
}
