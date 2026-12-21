namespace Sandbreaker.Simulation.Core;

/// <summary>SplitMix64 generator. The only source of randomness allowed in the simulation.</summary>
public sealed class DeterministicRandom(ulong seed)
{
    private ulong _state = seed;

    public ulong NextULong()
    {
        ulong z = _state += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>A number in 0..max-1. Returns 0 when max is 1 or less.</summary>
    public int Next(int max) => max <= 1 ? 0 : (int)((NextULong() >> 32) * (ulong)max >> 32);

    /// <summary>A number in min..max, both ends included.</summary>
    public int Range(int min, int max) => min + Next(max - min + 1);

    public void Sync(StateSync s) => s.ULong(ref _state);
}
