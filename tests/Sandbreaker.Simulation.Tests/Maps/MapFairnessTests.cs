using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Sandbreaker.Simulation.Data;
using Xunit;

namespace Sandbreaker.Simulation.Tests.Maps;

public class MapFairnessTests
{
    public static TheoryData<string> MapIds()
    {
        var ids = new TheoryData<string>();
        foreach (var path in Directory.GetFiles(MapFolder(), "*.json").Order(StringComparer.Ordinal))
        {
            ids.Add(Path.GetFileNameWithoutExtension(path));
        }

        return ids;
    }

    [Theory]
    [MemberData(nameof(MapIds))]
    public void EveryMapIsFair(string id)
    {
        var map = Load(id);

        Assert.Equal(id, map.Id);
        Assert.Empty(MapFairness.Check(map));
    }

    [Theory]
    [MemberData(nameof(MapIds))]
    public void EveryMapHasItsTexts(string id)
    {
        var locale = Path.Combine(MapFolder(), "..", "..", "locale", "en.json");
        using var texts = JsonDocument.Parse(File.ReadAllText(locale));

        foreach (var key in new[] { $"map.{id}.name", $"map.{id}.description" })
        {
            Assert.True(texts.RootElement.TryGetProperty(key, out var text), $"{key} is missing in en.json");
            Assert.False(string.IsNullOrWhiteSpace(text.GetString()), $"{key} is empty in en.json");
        }
    }

    [Fact]
    public void LessRockInOneBaseIsReported()
    {
        var map = Load("twin-ledges");
        var start = map.StartPositions[0];

        AssertProblem(Paint(map, start.X + 4, start.Y, 1, 1, '.'), "buildable rock");
    }

    [Fact]
    public void FirstFieldCloserToOneBaseIsReported()
    {
        var map = Load("twin-ledges");
        var start = map.StartPositions[0];

        AssertProblem(Paint(map, start.X + 3, start.Y, 1, 1, 'c'), "distance to the first crystal field");
    }

    [Fact]
    public void BaseWithASingleWayInIsReported()
    {
        // A wall around the north-west base with one gap, five tiles wide.
        var walled = Paint(Paint(Load("twin-ledges"), 27, 0, 2, 29, '^'), 0, 27, 29, 2, '^');

        AssertProblem(Paint(walled, 27, 20, 2, 5, '.'), "start 1 needs at least two ways in");
    }

    [Fact]
    public void RockBesideTheRichFieldIsReported()
    {
        AssertProblem(Paint(Load("twin-ledges"), 32, 25, 1, 1, '#'), "must be exposed");
    }

    private static void AssertProblem(MapData map, string expected) =>
        Assert.Contains(MapFairness.Check(map), problem => problem.Contains(expected, StringComparison.Ordinal));

    private static MapData Paint(MapData map, int left, int top, int width, int height, char symbol) => map with
    {
        Terrain = map.Terrain.Select((row, y) => y < top || y >= top + height
            ? row
            : row[..left] + new string(symbol, width) + row[(left + width)..]).ToArray(),
    };

    private static MapData Load(string id) => MapData.Parse(File.ReadAllText(Path.Combine(MapFolder(), $"{id}.json")));

    private static string MapFolder()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            var maps = Path.Combine(folder.FullName, "game", "data", "maps");
            if (Directory.Exists(maps))
            {
                return maps;
            }
        }

        throw new DirectoryNotFoundException("game/data/maps was not found above the test folder.");
    }
}
