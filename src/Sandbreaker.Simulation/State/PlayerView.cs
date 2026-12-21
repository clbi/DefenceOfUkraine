using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Simulation.State;

/// <summary>
/// What one player is allowed to know. The AI uses it so that it cannot cheat, and the client uses
/// it to decide what to draw.
/// </summary>
public sealed class PlayerView(Simulation simulation, int seat)
{
    public Simulation Simulation { get; } = simulation;
    public int Seat { get; } = seat;
    public World World => Simulation.World;
    public GameData Data => Simulation.Data;
    public Player Player => World.Players[Seat];

    public bool IsExplored(int cell) => Player.Vision[cell] != Player.Unexplored;
    public bool IsVisible(int cell) => Player.Vision[cell] == Player.Visible;

    public bool CanSee(Unit unit) =>
        World.AreAllies(Seat, unit.Owner)
        || (IsVisible(World.CellAtWorld(unit.X, unit.Y)) && (!unit.Def.Cloaked || Simulation.IsDetected(unit, Seat)));

    public bool CanSee(Building building)
    {
        if (World.AreAllies(Seat, building.Owner))
        {
            return true;
        }
        for (int y = building.TileY; y < building.TileY + building.Def.Height; y++)
        {
            for (int x = building.TileX; x < building.TileX + building.Def.Width; x++)
            {
                if (IsVisible(World.CellOf(x, y)))
                {
                    return true;
                }
            }
        }
        return false;
    }

    public bool CanSee(SandBeast beast) => beast.IsVisible && IsVisible(World.CellAtWorld(beast.X, beast.Y));

    public IEnumerable<Unit> OwnUnits() => World.Units.Where(unit => unit.Owner == Seat);
    public IEnumerable<Building> OwnBuildings() => World.Buildings.Where(building => building.Owner == Seat);
    public IEnumerable<Unit> VisibleEnemyUnits() =>
        World.Units.Where(unit => !World.AreAllies(Seat, unit.Owner) && CanSee(unit));
    public IEnumerable<Building> VisibleEnemyBuildings() =>
        World.Buildings.Where(building => !World.AreAllies(Seat, building.Owner) && CanSee(building));
}
