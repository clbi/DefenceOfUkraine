using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.Scenario;

namespace Sandbreaker.Simulation.Tests.Scenario;

/// <summary>Starts real missions, and small ones written in a test.</summary>
internal static class Missions
{
    private static readonly string CampaignDirectory = Path.Combine(TestWorld.GameDirectory, "data/campaign");

    public static CampaignData Campaign { get; } = CampaignData.LoadFromDirectory(CampaignDirectory);

    public static MapData Map(Mission mission) =>
        MapData.Parse(File.ReadAllText(Path.Combine(TestWorld.GameDirectory, $"data/maps/campaign/{mission.Region.Map}.json")));

    public static Simulation Start(string key, int bonus = 0)
    {
        Mission mission = Campaign.Mission(key);
        return new Simulation(TestWorld.Data, Map(mission), ScenarioSetup.Settings(mission, TestWorld.Data, 1, "Test", bonus), mission);
    }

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
