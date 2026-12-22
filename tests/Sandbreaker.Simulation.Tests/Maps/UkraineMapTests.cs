using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Sandbreaker.Simulation.Data;
using Xunit;

namespace Sandbreaker.Simulation.Tests.Maps;

/// <summary>The maps of Defence of Ukraine, where one side of the map plays against the other.</summary>
public class UkraineMapTests
{
    private static readonly string Folder = Path.Combine(TestWorld.GameDirectory, "data", "ukraine", "maps");

    public static TheoryData<string> MapIds() =>
        new(Directory.GetFiles(Folder, "*.json").Order(StringComparer.Ordinal).Select(path => Path.GetFileNameWithoutExtension(path)));

    [Theory]
    [MemberData(nameof(MapIds))]
    public void EveryMapIsFair(string id)
    {
        MapData map = Load(id);
        Assert.Equal(id, map.Id);
        Assert.Empty(MapFairness.Check(map, teams: true));
    }

    [Theory]
    [MemberData(nameof(MapIds))]
    public void EveryBridgeEndsOnOpenLand(string id)
    {
        MapData map = Load(id);
        for (int top = 1; top < map.Height; top++)
        {
            for (int left = 1; left < map.Width; left++)
            {
                if (!IsDeck(left, top) || IsDeck(left - 1, top) || IsDeck(left, top - 1))
                {
                    continue;
                }
                int width = 1, height = 1;
                while (IsDeck(left + width, top)) width++;
                while (IsDeck(left, top + height)) height++;
                for (int i = 0; i < Math.Min(width, height); i++)
                {
                    AssertOpenLand(height > width ? left + i : left - 1, height > width ? top - 1 : top + i);
                    AssertOpenLand(height > width ? left + i : left + width, height > width ? top + height : top + i);
                }
            }
        }

        bool IsDeck(int x, int y) => x < map.Width && y < map.Height && map.Terrain[y][x] == '=';
        void AssertOpenLand(int x, int y) =>
            Assert.True(".~#cC".Contains(map.Terrain[y][x]), $"the bridge does not end on open land at {x}, {y}");
    }

    [Theory]
    [MemberData(nameof(MapIds))]
    public void EveryMapHasItsTexts(string id)
    {
        using var texts = JsonDocument.Parse(File.ReadAllText(Path.Combine(TestWorld.GameDirectory, "locale", "ukraine", "en.json")));
        foreach (string key in new[] { $"map.{id}.name", $"map.{id}.description" })
        {
            Assert.True(texts.RootElement.TryGetProperty(key, out JsonElement text), $"{key} is missing in ukraine/en.json");
            Assert.False(string.IsNullOrWhiteSpace(text.GetString()), $"{key} is empty in ukraine/en.json");
        }
    }

    private static MapData Load(string id) => MapData.Parse(File.ReadAllText(Path.Combine(Folder, $"{id}.json")));
}
