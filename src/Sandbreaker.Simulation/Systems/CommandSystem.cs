using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

internal sealed class CommandSystem(Simulation sim)
{
    private readonly Simulation _sim = sim;

    public void Execute(GameCommand command) { }
}
