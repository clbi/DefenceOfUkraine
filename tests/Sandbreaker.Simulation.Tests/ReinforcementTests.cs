using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

public class ReinforcementTests
{
    /// <summary>The first game's data, where allies send tanks to the first faction.</summary>
    private static GameData Data { get; } = new(name =>
    {
        string text = File.ReadAllText(Path.Combine(TestWorld.GameDirectory, "data/balance", name));
        int first = text.IndexOf("\"reinforcements\": null", StringComparison.Ordinal);
        return name != "factions.json" ? text : text.Remove(first, "\"reinforcements\": null".Length).Insert(first, """
            "reinforcements": { "firstTicks": 200, "intervalTicks": 300, "warningTicks": 100, "packages": [
              { "from": "nato", "weight": 1, "notBeforeTicks": 0, "units": [{ "unit": "battle_tank", "count": 2 }] },
              { "from": "eu", "weight": 1000000, "notBeforeTicks": 300, "units": [{ "unit": "siege_vehicle", "count": 1 }] }] }
            """);
    });

    private static Simulation Start()
    {
        MatchSettings settings = TestWorld.Settings();
        return new Simulation(Data, TestWorld.FlatMap(), settings);
    }

    private static int Count(Simulation sim, string id) => sim.World.Units.Count(unit => unit.Def.Id == id);

    [Fact]
    public void ArriveAtTheBaseOnTime()
    {
        Simulation sim = Start();
        sim.Building(0, "fabrication_hub", 14, 14);
        sim.Run(100);
        SimEvent announced = Assert.Single(sim.Events, e => e.Type == SimEventType.ReinforcementsAnnounced);
        Assert.Equal((0, 0), (announced.Seat, announced.TypeIndex));
        sim.Run(99);
        Assert.Equal(0, Count(sim, "battle_tank"));
        sim.Step([]);
        Assert.Single(sim.Events, e => e.Type == SimEventType.ReinforcementsArrived);
        Assert.Equal(2, sim.World.Units.Count(unit => unit.Def.Id == "battle_tank" && unit.Owner == 0));
        Assert.Equal(5000, sim.World.Players[0].Credits);

        // The heavy package was not allowed the first time.
        sim.Run(300);
        Assert.Equal((2, 1), (Count(sim, "battle_tank"), Count(sim, "siege_vehicle")));
    }

    [Fact]
    public void WaitForABuilding()
    {
        Simulation sim = Start();
        sim.Run(250);
        Assert.Equal(0, Count(sim, "battle_tank"));
        sim.Building(0, "power_plant", 14, 14);
        sim.Step([]);
        Assert.Equal(2, Count(sim, "battle_tank"));
    }

    [Fact]
    public void ContinueFromASaveExactlyAsBefore()
    {
        Simulation sim = Start();
        sim.Building(0, "fabrication_hub", 14, 14);
        sim.Run(150);
        Simulation copy = Simulation.Load(Data, sim.Map, sim.Settings, sim.Save());
        sim.Run(500);
        copy.Run(500);
        Assert.Equal(sim.Checksum(), copy.Checksum());
    }

    [Fact]
    public void AreNotSentInSandbreaker()
    {
        Simulation sim = TestWorld.Create();
        sim.Building(0, "fabrication_hub", 14, 14);
        sim.Run(500);
        Assert.Equal(0, Count(sim, "battle_tank"));
    }
}
