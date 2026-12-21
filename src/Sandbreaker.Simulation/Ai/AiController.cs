using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>
/// Decides for a computer opponent. It reads the match only through <see cref="PlayerView"/>, so it
/// sees no more than a human would, and it acts only by returning commands.
/// </summary>
internal static class AiController
{
    /// <summary>Called once per tick for every living computer player. Must be deterministic.</summary>
    public static void Think(PlayerView view, AiMemory memory, List<GameCommand> output)
    {
    }
}
