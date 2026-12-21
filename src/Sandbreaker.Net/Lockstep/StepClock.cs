using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net;

internal static class StepClock
{
    /// <summary>Real seconds per step at the speed chosen for the match.</summary>
    public static double SecondsPerStep(MatchSettings settings) =>
        100.0 / (WorldMath.TicksPerSecond * Math.Max(10, settings.GameSpeedPercent));
}
