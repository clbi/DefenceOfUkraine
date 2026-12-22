using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation;

// Questions the client and the AI may ask. They never change anything.
public sealed partial class Simulation
{
    /// <summary>True when the producer and all required buildings are owned and the campaign allows it.</summary>
    public bool IsUnlocked(int seat, UnitDef unit) => Production.IsUnlocked(World.Players[seat], unit);
    public bool IsUnlocked(int seat, BuildingDef building) => Production.IsUnlocked(World.Players[seat], building);

    /// <summary>Price for this player, with faction modifiers.</summary>
    public int CostOf(int seat, UnitDef unit) => Production.CostOf(World.Players[seat], unit);
    public int CostOf(int seat, BuildingDef building) => building.Cost;
    public int SpaceportPrice(int seat, UnitDef unit) => Production.SpaceportPrice(World.Players[seat], unit);

    /// <summary>Ticks to build with the current factories and power.</summary>
    public int BuildTicksOf(int seat, UnitDef unit) => Production.BuildTicksOf(World.Players[seat], unit);
    public int BuildTicksOf(int seat, BuildingDef building) => Production.BuildTicksOf(World.Players[seat], building);

    /// <summary>The queue where this producer's items go.</summary>
    public ProductionQueue QueueOf(int seat, BuildingDef producer) =>
        World.Players[seat].Queues.First(queue => queue.ProducerIndex == producer.Index);

    /// <summary>How many items that queue holds with the current buildings.</summary>
    public int QueueLimitOf(int seat, BuildingDef producer) => Production.QueueLimitOf(World.Players[seat], producer);

    /// <summary>Progress of the first item in a queue, 0..1000.</summary>
    public int QueuePermille(int seat, ProductionQueue queue) => Production.QueuePermille(World.Players[seat], queue);

    public bool CanPlace(int seat, BuildingDef building, int tileX, int tileY) =>
        Production.CanPlace(seat, building, tileX, tileY);

    /// <summary>What selling the building gives back right now. Damage lowers it.</summary>
    public int SellRefund(Building building) => Production.SellRefund(building);

    /// <summary>Cloaked units are only seen up close.</summary>
    public bool IsDetected(Unit unit, int seat) => Vision.IsDetected(unit, seat);

    public bool CanEnter(UnitDef unit, int tileX, int tileY) => Movement.CanEverEnter(unit, tileX, tileY);
    public bool IsCrystal(int cell) => World.Crystal[cell] > 0;

    public bool IsTrench(int cell) => Trenches.IsTrench(cell);
    public bool CanDig(int cell) => Trenches.CanDig(cell);

    /// <summary>Infantry standing in a trench.</summary>
    public bool IsInTrench(Unit unit) => Trenches.Shelters(unit);

    /// <summary>All tiles of the trench a soldier stands in, or none for a unit outside.</summary>
    public IReadOnlyList<int> TrenchAround(Unit unit) => IsInTrench(unit) ? Trenches.Connected(unit.Cell, int.MaxValue) : [];

    /// <summary>The tiles an order to dig between two tiles covers.</summary>
    public IReadOnlyList<int> TrenchLine(int from, int to) => Trenches.Line(from, to);
}
