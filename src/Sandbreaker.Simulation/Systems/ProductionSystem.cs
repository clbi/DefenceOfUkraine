using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

internal sealed class ProductionSystem(Simulation sim)
{
    private readonly Simulation _sim = sim;

    public void Update() { }
    public void RollSpaceportPrices() { }
    public bool IsUnlocked(Player player, UnitDef unit) => true;
    public bool IsUnlocked(Player player, BuildingDef building) => true;
    public int CostOf(Player player, UnitDef unit) => unit.Cost;
    public int SpaceportPrice(Player player, UnitDef unit) => unit.Cost;
    public int BuildTicksOf(Player player, UnitDef unit) => unit.BuildTicks;
    public int BuildTicksOf(Player player, BuildingDef building) => building.BuildTicks;
    public int QueuePermille(Player player, ProductionQueue queue) => 0;
    public bool CanPlace(int seat, BuildingDef building, int x, int y) => true;
}
