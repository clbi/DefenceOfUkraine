using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>Chooses where buildings go. The same situation always gives the same site.</summary>
internal sealed class SitePlanner(Situation situation)
{
    private const int SearchMargin = 4;
    private const int HubSearchTiles = 30;

    /// <summary>Top left tile of the best allowed site, or null when there is none.</summary>
    public TilePoint? Find(BuildingDef def)
    {
        if (situation.Buildings.Count == 0)
        {
            return null;
        }
        // Everything has to be close to an existing building, so only their surroundings matter.
        int left = situation.Buildings.Min(building => building.TileX) - SearchMargin - def.Width;
        int right = situation.Buildings.Max(building => building.TileX + building.Def.Width) + SearchMargin;
        int top = situation.Buildings.Min(building => building.TileY) - SearchMargin - def.Height;
        int bottom = situation.Buildings.Max(building => building.TileY + building.Def.Height) + SearchMargin;

        TilePoint front = Front();
        TilePoint? crystal = def.Role == BuildingRole.Refinery ? NearestCrystal(situation.Base) : null;
        TilePoint? best = null;
        int bestScore = int.MaxValue;
        for (int y = Math.Max(0, top); y <= Math.Min(bottom, situation.World.Height - def.Height); y++)
        {
            for (int x = Math.Max(0, left); x <= Math.Min(right, situation.World.Width - def.Width); x++)
            {
                if (!IsOpen(x, y, def.Width, def.Height) || !situation.Rules.CanPlace(situation.Seat, def, x, y))
                {
                    continue;
                }
                var tile = new TilePoint(x, y);
                int score = Score(def, tile, front, crystal);
                if (score < bestScore)
                {
                    best = tile;
                    bestScore = score;
                }
            }
        }
        return best;
    }

    /// <summary>Lower is better. One tile of distance is 10 points.</summary>
    private int Score(BuildingDef def, TilePoint tile, TilePoint front, TilePoint? crystal)
    {
        // A free ring around each building keeps lanes open for vehicles.
        int score = 40 * BlockedRing(def, tile);
        if (def.Role == BuildingRole.Turret)
        {
            score = 10 * Situation.Distance(tile, front);
            foreach (Building other in situation.Buildings)
            {
                if (other.Def.Role == BuildingRole.Turret && Situation.Distance(tile, Situation.TileOf(other)) < 4)
                {
                    score += 60;
                }
            }
            return score;
        }
        score += 10 * Situation.Distance(tile, situation.Base);
        if (crystal is { } field)
        {
            score += 20 * Situation.Distance(tile, field);
        }
        else
        {
            // Everything but the refinery is safer at the back.
            score -= 3 * Situation.Distance(tile, front);
        }
        return score;
    }

    private int BlockedRing(BuildingDef def, TilePoint tile)
    {
        World world = situation.World;
        int blocked = 0;
        for (int y = tile.Y - 1; y <= tile.Y + def.Height; y++)
        {
            for (int x = tile.X - 1; x <= tile.X + def.Width; x++)
            {
                bool inside = x >= tile.X && y >= tile.Y && x < tile.X + def.Width && y < tile.Y + def.Height;
                if (!inside && world.InBounds(x, y) && situation.IsExplored(new TilePoint(x, y))
                    && world.FindBuilding(world.BuildingAt[world.CellOf(x, y)]) is { } other && other.Owner == situation.Seat)
                {
                    blocked++;
                }
            }
        }
        return blocked;
    }

    /// <summary>The side of the base that faces the enemies.</summary>
    public TilePoint Front()
    {
        int x = 0, y = 0, count = 0;
        foreach (Player enemy in situation.Enemies())
        {
            if (situation.StartOf(enemy.Seat) is { } start)
            {
                x += start.X;
                y += start.Y;
                count++;
            }
        }
        TilePoint towards = count > 0
            ? new TilePoint(x / count, y / count)
            : new TilePoint(situation.World.Width / 2, situation.World.Height / 2);
        TilePoint from = situation.Base;
        int distance = Situation.Distance(from, towards);
        if (distance == 0)
        {
            return from;
        }
        int reach = Math.Min(9, distance);
        return situation.Clamp(from.X + (towards.X - from.X) * reach / distance, from.Y + (towards.Y - from.Y) * reach / distance);
    }

    public TilePoint? NearestCrystal(TilePoint from)
    {
        TilePoint? best = null;
        int bestDistance = int.MaxValue;
        for (int cell = 0; cell < situation.World.CellCount; cell++)
        {
            if (situation.IsKnownCrystal(cell) && Situation.Distance(from, situation.TileOf(cell)) is var distance && distance < bestDistance)
            {
                best = situation.TileOf(cell);
                bestDistance = distance;
            }
        }
        return best;
    }

    public bool IsOpen(int left, int top, int width, int height)
    {
        for (int y = top; y < top + height; y++)
        {
            for (int x = left; x < left + width; x++)
            {
                if (!situation.IsOpenRock(x, y))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>Centre tile for a new fabrication hub, with room to build around it.</summary>
    public TilePoint? FindHubSite(TilePoint from, BuildingDef hub, int exceptCell)
    {
        TilePoint? best = null;
        int bestScore = int.MaxValue;
        for (int y = Math.Max(0, from.Y - HubSearchTiles); y <= Math.Min(situation.World.Height - 1, from.Y + HubSearchTiles); y++)
        {
            for (int x = Math.Max(0, from.X - HubSearchTiles); x <= Math.Min(situation.World.Width - 1, from.X + HubSearchTiles); x++)
            {
                if (situation.World.CellOf(x, y) == exceptCell || !IsOpen(x - hub.Width / 2, y - hub.Height / 2, hub.Width, hub.Height))
                {
                    continue;
                }
                int room = 0;
                for (int dy = -6; dy <= 6; dy += 3)
                {
                    for (int dx = -6; dx <= 6; dx += 3)
                    {
                        room += situation.IsOpenRock(x + dx, y + dy) ? 1 : 0;
                    }
                }
                int score = 2 * Situation.Distance(from, new TilePoint(x, y)) - room;
                if (score < bestScore)
                {
                    best = new TilePoint(x, y);
                    bestScore = score;
                }
            }
        }
        return best;
    }

    /// <summary>How many slabs it takes to cover the site.</summary>
    public int CountSlabs(BuildingDef def, TilePoint site, BuildingDef slab)
    {
        World world = situation.World;
        var covered = new bool[def.Width * def.Height];
        int slabs = 0;
        for (int y = 0; y < def.Height; y++)
        {
            for (int x = 0; x < def.Width; x++)
            {
                if (covered[y * def.Width + x] || world.Foundation[world.CellOf(site.X + x, site.Y + y)] != 0)
                {
                    continue;
                }
                slabs++;
                for (int cy = y; cy < Math.Min(def.Height, y + slab.Height); cy++)
                {
                    for (int cx = x; cx < Math.Min(def.Width, x + slab.Width); cx++)
                    {
                        covered[cy * def.Width + cx] = true;
                    }
                }
            }
        }
        return slabs;
    }

    /// <summary>The slab position that covers the most bare tiles of the site, or null when no slab helps.</summary>
    public TilePoint? FindSlab(BuildingDef def, TilePoint site, BuildingDef slab)
    {
        World world = situation.World;
        TilePoint? best = null;
        int bestCovered = 0;
        for (int y = Math.Max(0, site.Y - slab.Height + 1); y < site.Y + def.Height; y++)
        {
            for (int x = Math.Max(0, site.X - slab.Width + 1); x < site.X + def.Width; x++)
            {
                if (!situation.Rules.CanPlace(situation.Seat, slab, x, y))
                {
                    continue;
                }
                int covered = 0;
                for (int cy = Math.Max(y, site.Y); cy < Math.Min(y + slab.Height, site.Y + def.Height); cy++)
                {
                    for (int cx = Math.Max(x, site.X); cx < Math.Min(x + slab.Width, site.X + def.Width); cx++)
                    {
                        covered += world.Foundation[world.CellOf(cx, cy)] == 0 ? 1 : 0;
                    }
                }
                if (covered > bestCovered)
                {
                    best = new TilePoint(x, y);
                    bestCovered = covered;
                }
            }
        }
        return best;
    }
}
