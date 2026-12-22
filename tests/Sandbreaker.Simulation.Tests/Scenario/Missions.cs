using System.Text.Json;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.Scenario;

namespace Sandbreaker.Simulation.Tests.Scenario;

/// <summary>The campaigns of one game, with everything they need from its files.</summary>
internal sealed class GameCampaign(string folder)
{
    private readonly string _data = Path.Combine(TestWorld.GameDirectory, "data", folder);

    public GameData Data { get; } = GameData.LoadFromDirectory(Path.Combine(TestWorld.GameDirectory, "data", folder, "balance"));
    public CampaignData Campaign { get; } = CampaignData.LoadFromDirectory(Path.Combine(TestWorld.GameDirectory, "data", folder, "campaign"));

    /// <summary>The texts that belong to this game alone.</summary>
    public IReadOnlyDictionary<string, string> Texts { get; } = JsonSerializer.Deserialize<Dictionary<string, string>>(
        File.ReadAllText(Path.Combine(TestWorld.GameDirectory, "locale", folder, "en.json")))!;

    public IEnumerable<Mission> Missions =>
        from faction in Campaign.Factions
        from number in Enumerable.Range(1, CampaignData.StepCount)
        from step in Enumerable.Range(Campaign.FirstStep(number), Campaign.LastStep(number) - Campaign.FirstStep(number) + 1)
        select Campaign.Mission(faction, number, step);

    public Simulation Start(Mission mission, int bonus)
    {
        MapData map = MapData.Parse(File.ReadAllText(Path.Combine(_data, $"maps/campaign/{mission.Region.Map}.json")));
        return new Simulation(Data, map, ScenarioSetup.Settings(mission, Data, 1, "Test", bonus), mission);
    }
}

/// <summary>Starts real missions, and small ones written in a test.</summary>
internal static class Missions
{
    private static readonly string CampaignDirectory = Path.Combine(TestWorld.GameDirectory, "data/campaign");

    public static GameCampaign Sandbreaker { get; } = new("");
    public static GameCampaign Ukraine { get; } = new("ukraine");
    public static CampaignData Campaign => Sandbreaker.Campaign;

    /// <summary>The game that a mission key belongs to.</summary>
    public static GameCampaign GameOf(string key) => key.StartsWith("ukraine_", StringComparison.Ordinal) ? Ukraine : Sandbreaker;

    public static Mission Mission(string key) => GameOf(key).Campaign.Mission(key);

    public static Simulation Start(string key, int bonus = 0) => GameOf(key).Start(Mission(key), bonus);

    /// <summary>The first Halcyon mission with other content, on flat rock with a point in each corner and one in the middle.</summary>
    public static Simulation Custom(Func<MissionDef, MissionDef> change, int step = 1, Action<char[][]>? paint = null)
    {
        const string region = """
            {"schemaVersion":1,"regions":[{"id":"cairn_steps","column":0,"row":1,"map":"test","points":{
            "a":{"x":8,"y":8},"b":{"x":40,"y":8},"c":{"x":8,"y":40},"d":{"x":40,"y":40},"middle":{"x":24,"y":24}}}]}
            """;
        var campaign = new CampaignData(name => name == "regions.json" ? region : File.ReadAllText(Path.Combine(CampaignDirectory, name)));
        int number = step == 1 ? 1 : 4;
        var empty = new MissionDef
        {
            Id = campaign.MissionDef("halcyon", number).Id, Region = "cairn_steps", Maw = false,
            Seats =
            [
                new MissionSeat { Controller = MissionController.Human, Faction = "halcyon", Team = 0, Start = "a", Base = "player", Credits = 1000 },
                new MissionSeat { Controller = MissionController.Passive, Faction = "korrath", Team = 1, Start = "d" },
            ],
            Objectives = [new MissionObjective { Type = ObjectiveType.Survive, Amount = 100_000 }],
        };
        var mission = new Mission(campaign, change(empty), "halcyon", number, step);
        return new Simulation(TestWorld.Data, TestWorld.FlatMap(paint: paint), ScenarioSetup.Settings(mission, TestWorld.Data, 1, "Test", 0), mission);
    }
}
