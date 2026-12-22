using System.Text.RegularExpressions;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

/// <summary>Aircraft with missiles, and drones that fly into their target.</summary>
public class ArmedAircraftTests
{
    /// <summary>The first game's data with weapons on two units: the scout becomes a drone and the skylift a bomber.</summary>
    private static GameData Data { get; } = new(name =>
    {
        string text = File.ReadAllText(Path.Combine(TestWorld.GameDirectory, "data/balance", name));
        return name switch
        {
            "units.json" => Change(Change(Change(Change(Change(text, "scout", "category", "\"aircraft\""), "scout", "armor", "\"aircraft\""),
                "scout", "weapon", "\"shade_charge\""), "skylift", "weapon", "\"hailstorm_rockets\""), "skylift", "carriesHarvesters", "false"),
            "weapons.json" => Change(Change(text, "shade_charge", "none", "100"), "shade_charge", "light", "100"),
            _ => text,
        };
    });

    private static string Change(string json, string id, string key, string value) =>
        Regex.Replace(json, $"(\"id\": \"{id}\",.*?\"{key}\": )[^,\\n]+", $"${{1}}{value}", RegexOptions.Singleline);

    private static Simulation Start()
    {
        var sim = new Simulation(Data, TestWorld.FlatMap(), TestWorld.Settings());
        foreach (Unit unit in sim.World.Units.Where(unit => unit.Def.DeployDef is null).ToList())
        {
            Simulation.Consume(unit);
        }
        sim.World.RemoveDead();
        sim.Movement.Rebuild();
        return sim;
    }

    [Fact]
    public void DroneFindsATargetAndIsSpent()
    {
        Simulation sim = Start();
        Unit drone = sim.Unit(0, "scout", 20, 20);
        Unit enemy = sim.Unit(1, "harvester", 23, 20);
        int health = enemy.Health;
        sim.RunUntil(() => sim.World.FindUnit(drone.Id) is null, 200);
        Assert.True(sim.World.FindUnit(enemy.Id) is not { } hit || hit.Health < health);
    }

    [Fact]
    public void DronesShareTargetsBetweenThem()
    {
        Simulation sim = Start();
        for (int i = 0; i < 4; i++)
        {
            sim.Unit(0, "scout", 20, 20);
        }
        sim.Unit(1, "trooper", 23, 20);
        sim.Unit(1, "trooper", 23, 22);
        Unit[] drones = [.. sim.World.Units.Where(unit => unit.Def.IsDrone)];
        Assert.Equal(4, drones.Select(unit => unit.Cell).Distinct().Count());
        sim.Run(14);
        Assert.Equal(1, drones.Where(unit => unit.Order == UnitOrder.Attack).GroupBy(unit => unit.OrderTarget).Max(group => group.Count()));
    }

    [Fact]
    public void MovingDroneDoesNotTurnAside()
    {
        Simulation sim = Start();
        Unit drone = sim.Unit(0, "scout", 20, 20);
        sim.Unit(1, "trooper", 22, 22);
        Assert.True(sim.Order(CommandType.Move, drone, 30, 20));
        sim.Run(10);
        Assert.Equal(UnitOrder.Move, drone.Order);
    }

    [Fact]
    public void BomberFollowsAnAttackOrder()
    {
        Simulation sim = Start();
        Unit bomber = sim.Unit(0, "skylift", 14, 20);
        Building target = sim.Building(1, "power_plant", 30, 20);
        sim.Unit(0, "trooper", 28, 24);
        sim.Run(6);
        Assert.True(sim.Order(CommandType.Attack, bomber, target: target.Id));
        sim.RunUntil(() => target.Health < target.MaxHealth / 2, 3000);
        Assert.True(WorldMath.Distance(bomber.X, bomber.Y, target.CenterX, target.CenterY) > WorldMath.TileSize);
    }

    [Fact]
    public void GroupSpreadsOut()
    {
        Simulation sim = Start();
        Unit[] group = [.. Enumerable.Range(0, 5).Select(i => sim.Unit(0, "skylift", 10 + i, 10))];
        sim.Do(GameCommand.Units(CommandType.Move, 0, group.Select(unit => unit.Id), 30, 30));
        sim.Run(400);
        Assert.Equal(5, group.Select(unit => unit.Cell).Distinct().Count());
        Assert.All(group, unit => Assert.Equal(UnitOrder.Idle, unit.Order));
    }
}
