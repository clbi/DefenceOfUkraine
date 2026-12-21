using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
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
        int tick = view.World.Tick;
        if (tick < memory.NextThinkTick)
        {
            return;
        }
        AiProfile profile = AiProfile.For(view.Player.Controller);
        if (!memory.Started)
        {
            Start(view, memory);
        }
        memory.NextThinkTick = tick + profile.ThinkInterval;

        var situation = new Situation(view, memory, profile);
        var orders = new Orders(view.Seat, output);
        situation.UpdateMemory();

        int savings = new BaseBuilder(situation, orders).Run();
        new UnitProducer(situation, orders).Run(savings);
        new HarvesterManager(situation, orders).Run();
        new Scouting(situation, orders).Run();
        new ArmyCommander(situation, orders).Run();
    }

    private static void Start(PlayerView view, AiMemory memory)
    {
        // Its own generator: sharing the world's would let hidden events influence the decisions.
        memory.Random = new DeterministicRandom(view.Simulation.Settings.Seed * 31 + (ulong)view.Seat + 1);
        memory.StartTick = view.World.Tick;
        memory.Started = true;
    }
}
