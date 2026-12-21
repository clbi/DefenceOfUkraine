using System.Runtime.CompilerServices;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>
/// A* for single units and flow fields for groups. Every answer is a pure function of the terrain,
/// the buildings and the unit positions, so caches never affect the outcome.
/// </summary>
internal sealed class Pathfinder(World world, TerrainSpeedRules speeds)
{
    private const int StraightCost = 100;
    private const int DiagonalCost = 141;
    private const int StandingUnitPenalty = 800;
    private const int MaxFlowFields = 24;
    public const int Unreachable = int.MaxValue;

    public static readonly int[] StepX = [1, 1, 0, -1, -1, -1, 0, 1];
    public static readonly int[] StepY = [0, 1, 1, 1, 0, -1, -1, -1];

    private readonly PriorityQueue<int, long> _open = new();
    private readonly Dictionary<(int Class, int Goal), int[]> _flowFields = [];

    // Per movement class: 0 infantry, 1 vehicles.
    private readonly int[][] _enterCost = [new int[world.CellCount], new int[world.CellCount]];
    private readonly int[][] _region = [new int[world.CellCount], new int[world.CellCount]];
    private readonly int[] _cost = new int[world.CellCount];
    private readonly int[] _cameFrom = new int[world.CellCount];
    private readonly int[] _stamp = new int[world.CellCount];
    private readonly int[] _closed = new int[world.CellCount];
    private int _search;
    private bool _dirty = true;

    public static int ClassOf(UnitDef unit) => unit.IsInfantry ? 0 : 1;

    public void Invalidate()
    {
        _dirty = true;
        _flowFields.Clear();
    }

    private void Refresh()
    {
        if (!_dirty)
        {
            return;
        }
        _dirty = false;
        for (int kind = 0; kind < 2; kind++)
        {
            TerrainSpeeds table = kind == 0 ? speeds.Infantry : speeds.Vehicle;
            int[] costs = _enterCost[kind];
            for (int cell = 0; cell < costs.Length; cell++)
            {
                int percent = table.For(world.Terrain[cell]);
                int buildingId = world.BuildingAt[cell];
                bool blocked = percent <= 0
                    || (buildingId != 0 && world.FindBuilding(buildingId)?.Def.Role != BuildingRole.RepairPad);
                costs[cell] = blocked ? 0 : Math.Max(1, 10000 / percent);
            }
            LabelRegions(costs, _region[kind]);
        }
    }

    private void LabelRegions(int[] costs, int[] region)
    {
        Array.Clear(region);
        int label = 0;
        var queue = new Queue<int>();
        for (int start = 0; start < costs.Length; start++)
        {
            if (costs[start] == 0 || region[start] != 0)
            {
                continue;
            }
            region[start] = ++label;
            queue.Enqueue(start);
            while (queue.TryDequeue(out int cell))
            {
                int x = world.CellX(cell), y = world.CellY(cell);
                // Diagonal steps need both sides open, so straight steps decide what is connected.
                for (int direction = 0; direction < 8; direction += 2)
                {
                    int nx = x + StepX[direction], ny = y + StepY[direction];
                    if (!world.InBounds(nx, ny))
                    {
                        continue;
                    }
                    int next = world.CellOf(nx, ny);
                    if (costs[next] != 0 && region[next] == 0)
                    {
                        region[next] = label;
                        queue.Enqueue(next);
                    }
                }
            }
        }
    }

    public bool IsOpen(int kind, int cell)
    {
        Refresh();
        return _enterCost[kind][cell] != 0;
    }

    public bool AreConnected(int kind, int a, int b)
    {
        Refresh();
        return _region[kind][a] != 0 && _region[kind][a] == _region[kind][b];
    }

    /// <summary>True when a step between two neighbors does not cut a blocked corner.</summary>
    public bool CanStep(int kind, int from, int to)
    {
        Refresh();
        int[] costs = _enterCost[kind];
        if (costs[to] == 0)
        {
            return false;
        }
        int fx = world.CellX(from), fy = world.CellY(from), tx = world.CellX(to), ty = world.CellY(to);
        return fx == tx || fy == ty || (costs[world.CellOf(tx, fy)] != 0 && costs[world.CellOf(fx, ty)] != 0);
    }

    /// <summary>The cell nearest to the goal that can be reached from the start, or the start itself.</summary>
    public int NearestReachable(int kind, int start, int goal)
    {
        if (AreConnected(kind, start, goal))
        {
            return goal;
        }
        int limit = Math.Max(world.Width, world.Height);
        for (int radius = 1; radius < limit; radius++)
        {
            int best = -1;
            long bestDistance = long.MaxValue;
            foreach (int cell in Ring(goal, radius))
            {
                if (!AreConnected(kind, start, cell))
                {
                    continue;
                }
                // Among equals, the one on the unit's own side.
                long distance = CellDistanceSquared(cell, goal) * 4096 + CellDistanceSquared(cell, start);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = cell;
                }
            }
            if (best >= 0)
            {
                return best;
            }
        }
        return start;
    }

    public long CellDistanceSquared(int a, int b)
    {
        long dx = world.CellX(a) - world.CellX(b), dy = world.CellY(a) - world.CellY(b);
        return dx * dx + dy * dy;
    }

    /// <summary>All cells at one square distance from a centre, in a fixed order. Radius 0 is the centre.</summary>
    public IEnumerable<int> Ring(int center, int radius)
    {
        int cx = world.CellX(center), cy = world.CellY(center);
        if (radius == 0)
        {
            yield return center;
            yield break;
        }
        for (int y = cy - radius; y <= cy + radius; y++)
        {
            if ((uint)y >= (uint)world.Height)
            {
                continue;
            }
            int stepX = y == cy - radius || y == cy + radius ? 1 : radius * 2;
            for (int x = cx - radius; x <= cx + radius; x += stepX)
            {
                if ((uint)x < (uint)world.Width)
                {
                    yield return world.CellOf(x, y);
                }
            }
        }
    }

    /// <summary>
    /// Fills <paramref name="path"/> with the way to the goal, last step first. The goal must be
    /// connected to the start. Returns how many cells were examined.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public int FindPath(int kind, int start, int goal, List<int> path, Func<int, bool> standingUnitAt)
    {
        Refresh();
        path.Clear();
        if (start == goal)
        {
            return 0;
        }
        int[] costs = _enterCost[kind];
        _search++;
        _open.Clear();
        int sequence = 0, examined = 0;
        _stamp[start] = _search;
        _cost[start] = 0;
        _cameFrom[start] = -1;
        _open.Enqueue(start, 0);
        while (_open.TryDequeue(out int cell, out _))
        {
            if (_closed[cell] == _search)
            {
                continue;
            }
            _closed[cell] = _search;
            examined++;
            if (cell == goal)
            {
                for (int step = goal; step != start; step = _cameFrom[step])
                {
                    path.Add(step);
                }
                break;
            }
            int x = world.CellX(cell), y = world.CellY(cell);
            for (int direction = 0; direction < 8; direction++)
            {
                int nx = x + StepX[direction], ny = y + StepY[direction];
                if (!world.InBounds(nx, ny))
                {
                    continue;
                }
                int next = world.CellOf(nx, ny);
                if (_closed[next] == _search || costs[next] == 0)
                {
                    continue;
                }
                bool diagonal = (direction & 1) != 0;
                if (diagonal && (costs[world.CellOf(nx, y)] == 0 || costs[world.CellOf(x, ny)] == 0))
                {
                    continue;
                }
                int cost = _cost[cell] + (diagonal ? costs[next] * DiagonalCost / StraightCost : costs[next]);
                if (standingUnitAt(next))
                {
                    cost += StandingUnitPenalty;
                }
                if (_stamp[next] == _search && _cost[next] <= cost)
                {
                    continue;
                }
                _stamp[next] = _search;
                _cost[next] = cost;
                _cameFrom[next] = cell;
                _open.Enqueue(next, ((long)(cost + Estimate(nx, ny, goal)) << 32) | (uint)sequence++);
            }
        }
        return examined;
    }

    /// <summary>
    /// Slightly too high on purpose. The search then looks at far fewer tiles, and the way it
    /// finds is at most a quarter longer than the best one.
    /// </summary>
    private int Estimate(int x, int y, int goal)
    {
        int dx = Math.Abs(x - world.CellX(goal)), dy = Math.Abs(y - world.CellY(goal));
        return (Math.Max(dx, dy) * StraightCost + Math.Min(dx, dy) * (DiagonalCost - StraightCost)) * 5 / 4;
    }

    /// <summary>Travel cost from every cell to the goal. Shared by all units of a group.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public int[] FlowField(int kind, int goal)
    {
        Refresh();
        if (_flowFields.TryGetValue((kind, goal), out int[]? cached))
        {
            return cached;
        }
        if (_flowFields.Count >= MaxFlowFields)
        {
            _flowFields.Clear();
        }
        int[] costs = _enterCost[kind];
        var field = new int[world.CellCount];
        Array.Fill(field, Unreachable);
        field[goal] = 0;
        _open.Clear();
        int sequence = 0;
        _open.Enqueue(goal, 0);
        while (_open.TryDequeue(out int cell, out long priority))
        {
            if (field[cell] < (int)(priority >> 32))
            {
                continue;
            }
            int x = world.CellX(cell), y = world.CellY(cell);
            for (int direction = 0; direction < 8; direction++)
            {
                int nx = x + StepX[direction], ny = y + StepY[direction];
                if (!world.InBounds(nx, ny))
                {
                    continue;
                }
                int next = world.CellOf(nx, ny);
                bool diagonal = (direction & 1) != 0;
                if (costs[next] == 0
                    || (diagonal && (costs[world.CellOf(nx, y)] == 0 || costs[world.CellOf(x, ny)] == 0)))
                {
                    continue;
                }
                int cost = field[cell] + (diagonal ? costs[cell] * DiagonalCost / StraightCost : costs[cell]);
                if (cost < field[next])
                {
                    field[next] = cost;
                    _open.Enqueue(next, ((long)cost << 32) | (uint)sequence++);
                }
            }
        }
        _flowFields[(kind, goal)] = field;
        return field;
    }
}
