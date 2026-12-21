using Sandbreaker.Net;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>An enemy building as it looked when it was last seen.</summary>
public sealed record RememberedBuilding(int TypeIndex, int Owner, int TileX, int TileY);

/// <summary>What the viewed player may see. Everything that is drawn or heard asks this first.</summary>
public sealed class Sight(IMatchSession session)
{
    private const int MemoryInterval = 4;
    private readonly SortedDictionary<int, RememberedBuilding> _known = [];
    private int _seat = session.LocalSeat;

    /// <summary>Seat whose sight is used, or -1 to see everything.</summary>
    public int Seat
    {
        get => _seat;
        set
        {
            if (_seat != value)
            {
                _seat = value;
                _known.Clear();
            }
        }
    }

    public bool SeesAll => _seat < 0;

    /// <summary>Enemy buildings that are out of sight but were seen before.</summary>
    public IEnumerable<RememberedBuilding> Remembered => _known
        .Where(entry => World.FindBuilding(entry.Key) is not { } real || !Sees(real))
        .Select(entry => entry.Value);

    private World World => session.Simulation.World;
    private PlayerView View => session.Simulation.View(_seat);

    public bool Sees(Unit unit) => SeesAll || View.CanSee(unit);
    public bool Sees(Building building) => SeesAll || View.CanSee(building);
    public bool Sees(SandBeast beast) => SeesAll ? beast.IsVisible : View.CanSee(beast);
    public bool SeesCell(int cell) => SeesAll || View.IsVisible(cell);
    public bool SeesPoint(int worldX, int worldY) => SeesCell(World.CellAtWorld(worldX, worldY));
    public bool IsExplored(int cell) => SeesAll || View.IsExplored(cell);

    /// <summary>True for units and buildings of the viewed player and allies.</summary>
    public bool IsFriendly(int owner) => !SeesAll && World.AreAllies(_seat, owner);

    public RememberedBuilding? RememberedAt(int tileX, int tileY)
    {
        foreach (RememberedBuilding building in Remembered)
        {
            var def = session.Simulation.Data.Buildings[building.TypeIndex];
            if (tileX >= building.TileX && tileY >= building.TileY
                && tileX < building.TileX + def.Width && tileY < building.TileY + def.Height)
            {
                return building;
            }
        }
        return null;
    }

    public void AfterStep()
    {
        if (SeesAll || World.Tick % MemoryInterval != 0)
        {
            return;
        }
        foreach (Building building in World.Buildings)
        {
            if (IsFriendly(building.Owner))
            {
                _known.Remove(building.Id);
            }
            else if (Sees(building))
            {
                _known[building.Id] = new RememberedBuilding(building.TypeIndex, building.Owner, building.TileX, building.TileY);
            }
        }
        foreach (int id in _known.Keys.ToList())
        {
            if (World.FindBuilding(id) is null && SeesAnyTile(_known[id]))
            {
                _known.Remove(id);
            }
        }
    }

    private bool SeesAnyTile(RememberedBuilding building)
    {
        var def = session.Simulation.Data.Buildings[building.TypeIndex];
        for (int y = building.TileY; y < building.TileY + def.Height; y++)
        {
            for (int x = building.TileX; x < building.TileX + def.Width; x++)
            {
                if (SeesCell(World.CellOf(x, y)))
                {
                    return true;
                }
            }
        }
        return false;
    }
}
