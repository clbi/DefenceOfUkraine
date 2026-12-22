using System;
using System.Collections.Generic;
using System.Linq;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Simulation.Tests.Maps;

/// <summary>The rules for a fair map, as described in docs/maps.md.</summary>
public sealed class MapFairness
{
    private const int ClosedSquareRadius = 4;
    private const int ExposedDistance = 6;
    private const int StraightCost = 10;
    private const int DiagonalCost = 14;

    private readonly MapData _map;
    private readonly bool _teams;
    private readonly int _width;
    private readonly int _height;
    private readonly char[] _tiles;
    private readonly bool[] _wide;

    private MapFairness(MapData map, bool teams)
    {
        _map = map;
        _teams = teams;
        _width = map.Width;
        _height = map.Height;
        _tiles = string.Concat(map.Terrain).ToCharArray();
        _wide = new bool[_tiles.Length];
        for (var tile = 0; tile < _tiles.Length; tile++)
        {
            _wide[tile] = Square(tile, 1).Count(near => IsOpenToVehicles(_tiles[near])) == 9;
        }
    }

    /// <summary>Returns one message for every broken rule, so an empty list means a fair map.</summary>
    /// <param name="teams">The first half of the starts plays against the second half, and there is no Maw.</param>
    public static List<string> Check(MapData map, bool teams = false)
    {
        var problems = CheckHeader(map, teams);
        if (problems.Count == 0)
        {
            new MapFairness(map, teams).CheckRules(problems);
        }

        return problems;
    }

    private static List<string> CheckHeader(MapData map, bool teams)
    {
        var problems = new List<string>();
        Require(problems, map.NameKey == $"map.{map.Id}.name", "nameKey must be map.<id>.name");
        Require(problems, map.DescriptionKey == $"map.{map.Id}.description", "descriptionKey must be map.<id>.description");
        Require(problems, map.StartPositions.Count is >= 2 and <= 4, "a map needs two to four start positions");
        Require(problems, map.MaxPlayers == map.StartPositions.Count, "maxPlayers must equal the number of start positions");
        if (teams)
        {
            Require(problems, map.StartPositions.Count % 2 == 0, "both sides need equally many start positions");
            Require(problems, map.MawSpawns.Count == 0, "there is no Maw in this game");
        }
        else
        {
            Require(problems, map.StartPositions.Count != 4 || map.MawSpawns.Count == 2, "a four-player map needs two Maw spawns");
        }

        Require(
            problems,
            map.StartPositions.Concat(map.MawSpawns).All(spot => spot.X >= 1 && spot.Y >= 1 && spot.X < map.Width - 1 && spot.Y < map.Height - 1),
            "start positions and Maw spawns must lie inside the map");
        return problems;
    }

    private static void Require(List<string> problems, bool condition, string message)
    {
        if (!condition)
        {
            problems.Add(message);
        }
    }

    private void CheckRules(List<string> problems)
    {
        var starts = _map.StartPositions.Select(Index).ToArray();
        Require(problems, _map.MawSpawns.All(spot => IsSand(_tiles[Index(spot)])), "Maw spawns must be on sand, dunes or crystal");
        if (starts.Any(start => Square(start, 1).Any(tile => _tiles[tile] != '#')))
        {
            problems.Add("the 3x3 tiles around every start position must be rock");
            return;
        }

        var bases = starts.Select(start => Region(start, symbol => symbol == '#')).ToArray();
        RequireEqual(problems, "buildable rock in the base", bases.Select(plateau => plateau.Count));
        Require(problems, bases.Select(plateau => plateau.Min()).Distinct().Count() == bases.Length, "every start needs a rock plateau of its own");

        var distances = starts.Select(Distances).ToArray();
        var crystal = Tiles(symbol => symbol is 'c' or 'C');
        var rich = Tiles(symbol => symbol == 'C');
        if (crystal.Count == 0 || rich.Count == 0)
        {
            problems.Add("the map needs crystal fields and a rich field in the middle");
            return;
        }

        var firstFields = distances.Select(distance => crystal.MinBy(tile => distance[tile])).ToArray();
        var firstDistances = distances.Select((distance, slot) => distance[firstFields[slot]]).ToArray();
        var firstSizes = firstFields.Select(tile => Region(tile, symbol => symbol is 'c' or 'C').Count).ToArray();
        var richDistances = distances.Select(distance => rich.Min(tile => distance[tile])).ToArray();
        RequireEqual(problems, "distance to the first crystal field", firstDistances);
        RequireEqual(problems, "size of the first crystal field", firstSizes);
        RequireEqual(problems, "distance to the rich field", richDistances);
        Require(problems, richDistances.All(distance => distance != int.MaxValue), "vehicles must be able to reach the rich field");
        Require(problems, firstDistances.Max() < richDistances.Min(), "the first crystal field must be closer than the rich field");
        Require(problems, rich.Count >= firstSizes.Max(), "the rich field must be at least as large as a first field");
        Require(
            problems,
            Math.Abs((2 * rich.Average(X)) - (_width - 1)) <= _width / 8.0 && Math.Abs((2 * rich.Average(Y)) - (_height - 1)) <= _height / 8.0,
            "the rich field must be in the middle of the map");
        Require(problems, rich.All(tile => Square(tile, ExposedDistance).All(near => _tiles[near] != '#')), $"the rich field must be exposed, with no rock within {ExposedDistance} tiles");

        for (var slot = 0; slot < bases.Length; slot++)
        {
            var others = bases.Where((_, other) => _teams ? !SameSide(slot, other) : other != slot).SelectMany(plateau => plateau).ToHashSet();
            Require(problems, HasTwoWaysIn(bases[slot], others), $"start {slot + 1} needs at least two ways in");
            if (_teams)
            {
                var toAllies = starts.Where((_, other) => SameSide(slot, other)).Max(tile => distances[slot][tile]);
                var toEnemies = starts.Where((_, other) => !SameSide(slot, other)).Min(tile => distances[slot][tile]);
                Require(problems, toAllies < toEnemies, $"start {slot + 1} must be closer to its ally than to an enemy");
            }
        }
    }

    private bool SameSide(int slot, int other) => slot < _map.StartPositions.Count / 2 == other < _map.StartPositions.Count / 2;

    private static void RequireEqual(List<string> problems, string what, IEnumerable<int> values)
    {
        var list = values.ToArray();
        Require(problems, list.Distinct().Count() == 1, $"{what} must be equal for all starts, but is {string.Join(", ", list)}");
    }

    /// <summary>
    /// There are two ways in when no single closed square cuts the base off from the others.
    /// Only squares that touch one open route need testing, since all others leave that route open.
    /// </summary>
    private bool HasTwoWaysIn(List<int> plateau, HashSet<int> others)
    {
        var route = WideRoute(plateau, others, closedCenter: null);
        return route.Count > 0
            && route.SelectMany(tile => Square(tile, ClosedSquareRadius)).Distinct().AsParallel()
                .All(center => WideRoute(plateau, others, center).Count > 0);
    }

    /// <summary>The shortest route that stays three tiles wide, or an empty list.</summary>
    private List<int> WideRoute(List<int> from, HashSet<int> to, int? closedCenter)
    {
        bool IsOpen(int tile) => _wide[tile]
            && (closedCenter is not { } center
                || Math.Abs(X(tile) - X(center)) > ClosedSquareRadius
                || Math.Abs(Y(tile) - Y(center)) > ClosedSquareRadius);

        var previous = new int[_tiles.Length];
        Array.Fill(previous, -1);
        var queue = new Queue<int>();
        foreach (var tile in from.Where(IsOpen))
        {
            previous[tile] = tile;
            queue.Enqueue(tile);
        }

        while (queue.TryDequeue(out var tile))
        {
            if (to.Contains(tile))
            {
                var route = new List<int> { tile };
                while (previous[tile] != tile)
                {
                    tile = previous[tile];
                    route.Add(tile);
                }

                return route;
            }

            foreach (var next in Neighbours(tile))
            {
                if (previous[next] < 0 && IsOpen(next))
                {
                    previous[next] = tile;
                    queue.Enqueue(next);
                }
            }
        }

        return new List<int>();
    }

    /// <summary>Vehicle travel cost from a tile. Dunes cost double.</summary>
    private int[] Distances(int start)
    {
        var distance = new int[_tiles.Length];
        Array.Fill(distance, int.MaxValue);
        distance[start] = 0;
        var queue = new PriorityQueue<int, int>();
        queue.Enqueue(start, 0);
        while (queue.TryDequeue(out var tile, out var cost))
        {
            if (cost > distance[tile])
            {
                continue;
            }

            foreach (var next in Square(tile, 1).Where(next => next != tile && IsOpenToVehicles(_tiles[next])))
            {
                var diagonal = X(next) != X(tile) && Y(next) != Y(tile);
                if (diagonal && !(IsOpenToVehicles(_tiles[At(X(next), Y(tile))]) && IsOpenToVehicles(_tiles[At(X(tile), Y(next))])))
                {
                    continue;
                }

                var step = (diagonal ? DiagonalCost : StraightCost) * (_tiles[next] == '~' ? 2 : 1);
                if (cost + step < distance[next])
                {
                    distance[next] = cost + step;
                    queue.Enqueue(next, cost + step);
                }
            }
        }

        return distance;
    }

    private List<int> Region(int start, Func<char, bool> belongs)
    {
        var seen = new HashSet<int> { start };
        var region = new List<int> { start };
        for (var i = 0; i < region.Count; i++)
        {
            region.AddRange(Neighbours(region[i]).Where(next => belongs(_tiles[next]) && seen.Add(next)));
        }

        return region;
    }

    private IEnumerable<int> Neighbours(int tile)
    {
        if (X(tile) > 0) yield return tile - 1;
        if (X(tile) < _width - 1) yield return tile + 1;
        if (Y(tile) > 0) yield return tile - _width;
        if (Y(tile) < _height - 1) yield return tile + _width;
    }

    private IEnumerable<int> Square(int tile, int radius)
    {
        for (var y = Math.Max(0, Y(tile) - radius); y <= Math.Min(_height - 1, Y(tile) + radius); y++)
        {
            for (var x = Math.Max(0, X(tile) - radius); x <= Math.Min(_width - 1, X(tile) + radius); x++)
            {
                yield return At(x, y);
            }
        }
    }

    private List<int> Tiles(Func<char, bool> matches) =>
        Enumerable.Range(0, _tiles.Length).Where(tile => matches(_tiles[tile])).ToList();

    private static bool IsOpenToVehicles(char symbol) => symbol is not ('^' or 'w' or 'f' or 't');

    private static bool IsSand(char symbol) => symbol is '.' or '~' or 'c' or 'C';

    private int Index(TilePoint spot) => At(spot.X, spot.Y);

    private int At(int x, int y) => (y * _width) + x;

    private int X(int tile) => tile % _width;

    private int Y(int tile) => tile / _width;
}
