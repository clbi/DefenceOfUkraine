using System.Text.Json;

namespace Sandbreaker.Simulation.Data;

public enum Terrain : byte { Sand, Rock, Dunes, Mountain, Crystal, RichCrystal, Water, Bridge, Forest, Town, Road }

public static class TerrainExtensions
{
    public static bool IsSand(this Terrain terrain) =>
        terrain is Terrain.Sand or Terrain.Dunes or Terrain.Crystal or Terrain.RichCrystal;
}

public readonly record struct TilePoint(int X, int Y);

public enum RoadKind { Highway, Runway }

/// <summary>How the road tiles along a line look. Only for drawing: what matters to units is the terrain.</summary>
public sealed record MapRoad
{
    public required RoadKind Kind { get; init; }
    public required int Width { get; init; }
    public required IReadOnlyList<TilePoint> Points { get; init; }
}

/// <summary>A map as authored in game/data/maps/*.json.</summary>
public sealed record MapData
{
    public const int MaxSize = 256;

    public required int FormatVersion { get; init; }
    public required string Id { get; init; }
    public required string NameKey { get; init; }
    public required string DescriptionKey { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required int MaxPlayers { get; init; }

    /// <summary>One string per row, top row first. '.' sand, '#' rock, '~' dunes, '^' mountain, 'c' and 'C' crystal,
    /// 'w' water, '=' bridge, 'f' forest, 't' town, 'r' road.</summary>
    public required IReadOnlyList<string> Terrain { get; init; }
    public required IReadOnlyList<TilePoint> StartPositions { get; init; }
    public required IReadOnlyList<TilePoint> MawSpawns { get; init; }
    public IReadOnlyList<MapRoad> Roads { get; init; } = [];

    /// <summary>Hash of the file text. Players must have the same one to join a match.</summary>
    public string ContentHash { get; private set; } = "";

    public static MapData Parse(string json)
    {
        MapData map;
        try
        {
            map = JsonSerializer.Deserialize<MapData>(json, GameData.JsonOptions)
                ?? throw new InvalidDataException("The map file is empty.");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Map: {error.Message}", error);
        }
        map.Validate();
        map.ContentHash = GameData.HashText(json.ReplaceLineEndings("\n"));
        return map;
    }

    public Terrain TerrainAt(int x, int y) => Terrain[y][x] switch
    {
        '#' => Data.Terrain.Rock,
        '~' => Data.Terrain.Dunes,
        '^' => Data.Terrain.Mountain,
        'c' => Data.Terrain.Crystal,
        'C' => Data.Terrain.RichCrystal,
        'w' => Data.Terrain.Water,
        '=' => Data.Terrain.Bridge,
        'f' => Data.Terrain.Forest,
        't' => Data.Terrain.Town,
        'r' => Data.Terrain.Road,
        _ => Data.Terrain.Sand,
    };

    private void Validate()
    {
        Check(FormatVersion == 1, "unsupported formatVersion");
        Check(Width is >= 16 and <= MaxSize && Height is >= 16 and <= MaxSize, "size must be 16 to 256 tiles");
        Check(Terrain.Count == Height && Terrain.All(row => row.Length == Width), "terrain does not match width and height");
        Check(Terrain.All(row => row.All(c => ".#~^cCw=ftr".Contains(c))), "unknown terrain character");
        Check(MaxPlayers is >= 1 and <= 4 && StartPositions.Count >= MaxPlayers, "too few start positions");
        Check(StartPositions.Concat(MawSpawns).All(p => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height),
            "a position is outside the map");
        Check(Roads.All(road => road.Points.Count >= 2 && road.Width > 0), "a road needs two points and a width");

        void Check(bool ok, string problem)
        {
            if (!ok)
            {
                throw new InvalidDataException($"Map '{Id}': {problem}.");
            }
        }
    }
}
