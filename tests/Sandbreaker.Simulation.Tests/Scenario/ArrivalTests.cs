using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.Scenario;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests.Scenario;

/// <summary>Enemies that arrive by air or in a column, and the places where they are seen coming.</summary>
public class ArrivalTests
{
    /// <summary>Four soldiers fly from one corner to the middle, and leave for another corner.</summary>
    private static Simulation Start(string attack = "") => Missions.Custom(mission => mission with
    {
        Triggers =
        [
            new MissionTrigger
            {
                When = new MissionCondition { Type = ConditionType.Time, Amount = 5 },
                Spawn =
                [
                    new MissionSpawn
                    {
                        Seat = 1,
                        Units = new MissionUnits
                        {
                            Unit = "trooper", Count = 4, At = "middle", Attack = attack, Tag = "soldiers",
                            By = new MissionAircraft { Unit = "skylift", From = "d", Leave = "b", Tag = "aircraft" },
                        },
                    },
                ],
            },
        ],
    });

    private static Unit Aircraft(Simulation sim) => sim.World.Units.Single(unit => unit.Owner == 1 && unit.Def.IsAircraft);

    private static List<Unit> Soldiers(Simulation sim) => [.. sim.World.Units.Where(unit => unit.Owner == 1 && unit.Def.IsInfantry)];

    private static void RunUntil(Simulation sim, Func<bool> done)
    {
        for (int i = 0; i < 2000 && !done(); i++)
        {
            sim.Run(1);
        }
        Assert.True(done());
    }

    [Fact]
    public void SoldiersGetOutWhereTheAircraftLands()
    {
        Simulation sim = Start();
        sim.Run(6);
        Assert.Equal(4, Soldiers(sim).Count);
        Assert.All(Soldiers(sim), soldier => Assert.True(soldier.IsCarried));
        Assert.True(Aircraft(sim).IsInAir);

        RunUntil(sim, () => Soldiers(sim).All(soldier => !soldier.IsCarried));
        TilePoint middle = sim.Mission!.Point("middle");
        Assert.All(Soldiers(sim), soldier => Assert.True(
            Math.Abs(sim.World.CellX(soldier.Cell) - middle.X) <= 3 && Math.Abs(sim.World.CellY(soldier.Cell) - middle.Y) <= 3));
    }

    [Fact]
    public void AnAircraftThatLeavesIsNotCountedAsDestroyed()
    {
        Simulation sim = Start();
        sim.Run(6);
        Assert.Single(sim.World.Scenario.TagIds("aircraft"));
        RunUntil(sim, () => !sim.World.Units.Any(unit => unit.Owner == 1 && unit.Def.IsAircraft));
        Assert.Empty(sim.World.Scenario.TagIds("aircraft"));
        Assert.Equal(4, sim.World.Scenario.TagIds("soldiers").Count());
        Assert.Equal(0, sim.World.Players[1].Stats.UnitsLost);
    }

    [Fact]
    public void EverybodyAboardIsLostWithTheAircraft()
    {
        Simulation sim = Start();
        sim.Run(10);
        Aircraft(sim).Health = 0;
        sim.Run(2);
        Assert.DoesNotContain(sim.World.Units, unit => unit.Owner == 1);
        Assert.Single(sim.World.Scenario.TagIds("aircraft"));
    }

    [Fact]
    public void SoldiersAttackOnceTheyAreOut()
    {
        Simulation sim = Start(attack: "a");
        sim.Run(6);
        RunUntil(sim, () => Soldiers(sim).All(soldier => !soldier.IsCarried));
        Assert.Contains(Soldiers(sim), soldier => soldier.Order == UnitOrder.AttackMove);
    }

    [Fact]
    public void GroundWeaponsHitAnAircraftOnlyWhileItStandsOnTheGround()
    {
        Simulation sim = Start();
        sim.Run(6);
        Unit aircraft = Aircraft(sim);
        Assert.Equal(ArmorType.Aircraft, aircraft.Armor);
        Unit tank = sim.Unit(0, "battle_tank", 22, 20);
        int before = aircraft.Health;
        while (aircraft.IsInAir)
        {
            Assert.Equal(before, aircraft.Health);
            sim.Run(1);
        }
        Assert.Equal(ArmorType.Light, aircraft.Armor);
        RunUntil(sim, () => aircraft.Health < before || aircraft.Order == UnitOrder.Leave);
        Assert.True(aircraft.Health < before, $"{tank.Def.Id} never hit it");
    }

    [Fact]
    public void ALandingContinuesAfterLoading()
    {
        Simulation sim = Start(attack: "a");
        sim.Run(40);
        Simulation copy = Simulation.Load(sim.Data, sim.Map, sim.Settings, sim.Save(), sim.Mission);
        sim.Run(600);
        copy.Run(600);
        Assert.Equal(sim.Checksum(), copy.Checksum());
    }

    [Fact]
    public void AColumnStandsInALine()
    {
        Simulation sim = Missions.Custom(mission => mission with
        {
            Seats = [mission.Seats[0], mission.Seats[1] with { Units = [new MissionUnits { Unit = "armored_car", Count = 5, At = "b", To = "d" }] }],
        });
        Assert.Equal([8, 16, 24, 32, 40], sim.World.Units.Where(unit => unit.Owner == 1).Select(unit => sim.World.CellY(unit.Cell)).Order());
        Assert.All(sim.World.Units.Where(unit => unit.Owner == 1), unit => Assert.Equal(40, sim.World.CellX(unit.Cell)));
    }

    [Fact]
    public void AWatchedPlaceStaysInSight()
    {
        static Simulation Start(params MissionWatch[] watch) => Missions.Custom(mission => mission with
        {
            Seats = [mission.Seats[0] with { Watch = watch }, .. mission.Seats.Skip(1)],
        });
        static bool Sees(Simulation sim, int seat)
        {
            sim.Run(10);
            TilePoint middle = sim.Mission!.Point("middle");
            return sim.World.Players[seat].Vision[sim.World.CellOf(middle.X, middle.Y)] == Player.Visible;
        }

        Assert.False(Sees(Start(), 0));
        Simulation watched = Start(new MissionWatch { At = "middle", Radius = 4 });
        Assert.True(Sees(watched, 0));
        Assert.False(Sees(watched, 1));
    }
}
