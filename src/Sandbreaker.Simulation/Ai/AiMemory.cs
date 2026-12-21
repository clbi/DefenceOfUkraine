using Sandbreaker.Simulation.Core;

namespace Sandbreaker.Simulation.Ai;

/// <summary>What a computer opponent remembers between decisions. Saved and hashed with the player.</summary>
public sealed class AiMemory
{
    public int NextThinkTick;

    public void Sync(StateSync s)
    {
        s.Int(ref NextThinkTick);
    }
}
