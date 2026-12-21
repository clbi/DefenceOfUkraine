using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

internal sealed class MovementSystem(Simulation sim)
{
    private readonly Simulation _sim = sim;

    public void Update() { }
    public void Rebuild() { }
    public bool CanEverEnter(UnitDef unit, int x, int y) => true;
}
