namespace Sandbreaker.Simulation.Tests.Scenario;

/// <summary>A class of its own, so that it runs next to the other tests.</summary>
public class IdleMissionTests
{
    /// <summary>The harvester works without orders, so a low credit goal could be met by waiting.</summary>
    [Theory]
    [MemberData(nameof(CampaignDataTests.AllMissions), MemberType = typeof(CampaignDataTests))]
    public void NoMissionIsWonWithoutCommands(string key)
    {
        // Longer than every survive objective, and than it takes to fill the storage of a starting base.
        const int twentyMinutes = 24_000;
        Simulation sim = Missions.Start(key);
        while (sim.World.Tick < twentyMinutes && !sim.World.Finished)
        {
            sim.Step([]);
        }
        Assert.False(sim.World.Finished && sim.World.WinningTeam == sim.World.Players[0].Team, $"{key} was won at tick {sim.World.Tick}");
    }

    [Fact]
    public void OneSiloIsEnoughForTheFirstCreditGoal()
    {
        Simulation sim = Missions.Start("halcyon_01@1");
        Assert.True(sim.QueueBuilding(0, "silo"));
        bool placed = false;
        while (sim.World.Tick < 24_000 && !sim.World.Finished)
        {
            sim.Run(20);
            for (int cell = 0; !placed && cell < sim.World.Width * sim.World.Height; cell++)
            {
                int x = cell % sim.World.Width, y = cell / sim.World.Width;
                placed = sim.CanPlace(0, sim.Data.Building("silo"), x, y) && sim.Place(0, "silo", x, y);
            }
        }
        Assert.True(placed);
        Assert.True(sim.World.Finished && sim.World.WinningTeam == sim.World.Players[0].Team, $"{sim.World.Players[0].Cash} in cash at the end");
    }
}
