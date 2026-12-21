using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

internal static class Geometry
{
    /// <summary>Tiles between a building and a tile. 0 is inside, 1 is right next to it.</summary>
    public static int TilesFrom(Building building, int x, int y)
    {
        int dx = Math.Max(0, Math.Max(building.TileX - x, x - (building.TileX + building.Def.Width - 1)));
        int dy = Math.Max(0, Math.Max(building.TileY - y, y - (building.TileY + building.Def.Height - 1)));
        return Math.Max(dx, dy);
    }

    /// <summary>World distance from a point to the nearest edge of a building.</summary>
    public static int DistanceTo(Building building, int x, int y)
    {
        int nearestX = Math.Clamp(x, building.TileX * WorldMath.TileSize, (building.TileX + building.Def.Width) * WorldMath.TileSize);
        int nearestY = Math.Clamp(y, building.TileY * WorldMath.TileSize, (building.TileY + building.Def.Height) * WorldMath.TileSize);
        return WorldMath.Distance(x, y, nearestX, nearestY);
    }
}
