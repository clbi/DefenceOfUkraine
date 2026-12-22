using System.Text.Json;
using Sandbreaker.Simulation.Ai;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

/// <summary>Every game in the program has all that the shared code asks for.</summary>
public class GameFilesTests
{
    /// <summary>Folders inside data, locale and assets/art. The first game keeps its files at the top.</summary>
    public static TheoryData<string> Games => ["", "ukraine"];

    private static GameData Data(string game) =>
        GameData.LoadFromDirectory(Path.Combine(TestWorld.GameDirectory, "data", game, "balance"));

    private static JsonElement Json(params string[] path) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine([TestWorld.GameDirectory, .. path]))).RootElement;

    [Theory]
    [MemberData(nameof(Games))]
    public void EveryFactionHasWhatTheComputerOpponentWants(string game)
    {
        GameData data = Data(game);
        string[] kinds = [.. new[] { Controller.AiEasy, Controller.AiNormal, Controller.AiHard }
            .SelectMany(level => AiProfile.For(level).BuildOrder).Distinct()];
        foreach (FactionDef faction in data.Factions)
        {
            BuildingDef[] buildings = [.. data.Buildings.Where(building => building.IsFor(faction))];
            Assert.Empty(kinds.Except(buildings.Select(building => building.Kind)));
            Assert.All(new[] { BuildingRole.FabricationHub, BuildingRole.Foundation, BuildingRole.Silo },
                role => Assert.Contains(buildings, building => building.Role == role));
            // What a building requires must be possible for the same faction.
            Assert.All(buildings, building => Assert.All(building.RequiresDefs, required => Assert.Contains(required, buildings)));

            UnitDef[] units = [.. data.Units.Where(unit => unit.IsFor(faction))];
            Assert.Contains(units, unit => unit.Kind == "scout" && unit.ProducerDef is not null);
            Assert.Contains(units, unit => unit.IsHarvester && unit.ProducerDef is not null);
            Assert.Contains(data.Rules.Start.Units, start => units.Any(unit => unit.Id == start.Unit && unit.DeployDef is not null));
            Assert.All(units.Where(unit => unit.ProducerDef is not null),
                unit => Assert.All(unit.RequiresDefs.Append(unit.ProducerDef!), required => Assert.Contains(required, buildings)));
        }
    }

    [Theory]
    [MemberData(nameof(Games))]
    public void EverythingHasAPictureOrStandsForSomethingThatHas(string game)
    {
        GameData data = Data(game);
        JsonElement art = Json("assets/art", game, "art_manifest.json");
        Check(data.Units, "units");
        Check(data.Buildings.Where(building => building.Role != BuildingRole.Foundation), "buildings");
        Check(data.Weapons, "weaponEffects");

        void Check(IEnumerable<Item> items, string group) => Assert.All(items, item => Assert.True(
            art.GetProperty(group).TryGetProperty(item.Id, out _) || art.GetProperty(group).TryGetProperty(item.Kind, out _),
            $"{item.Id} is not in {group}."));
    }

    [Theory]
    [MemberData(nameof(Games))]
    public void EverythingHasItsTexts(string game)
    {
        GameData data = Data(game);
        HashSet<string> texts = [.. Json("locale/en.json").EnumerateObject().Select(text => text.Name),
            .. Json("locale", game, "en.json").EnumerateObject().Select(text => text.Name)];
        string[] needed =
        [
            .. data.Units.Select(unit => $"unit.{unit.Id}.name"),
            .. data.Buildings.Select(building => $"building.{building.Id}.name"),
            .. data.Units.Where(unit => unit.ProducerDef is not null).Select(unit => $"hud.about.{unit.Id}"),
            .. data.Buildings.Where(building => building.IsBuildable).Select(building => $"hud.about.{building.Id}"),
            .. data.Factions.SelectMany(faction => new[] { $"faction.{faction.Id}.name", $"hud.palace.{faction.Id}" }),
        ];
        Assert.Empty(needed.Except(texts));
    }
}
