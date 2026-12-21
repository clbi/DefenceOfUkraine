using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.Scenario;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests.Scenario;

public class ScenarioRulesTests
{
    private static MissionObjective Goal(ObjectiveType type, int amount = 1, string target = "", string zone = "", string unit = "", int seat = 0, int bonus = 0, int[]? after = null) =>
        new() { Type = type, Amount = amount, Target = target, Zone = zone, Unit = unit, Seat = seat, Bonus = bonus, After = after ?? [] };

    private static MissionDef WithEnemy(MissionDef mission, MissionSeat enemy) => mission with { Seats = [mission.Seats[0], enemy] };

    private static ObjectiveStatus Status(Simulation sim, int index) => sim.World.Scenario.Objectives[index].Status;

    private static void Kill(Simulation sim, string tag, int count = int.MaxValue)
    {
        foreach (int id in sim.World.Scenario.TagIds(tag).Take(count).ToArray())
        {
            if (sim.World.FindUnit(id) is Unit unit)
            {
                unit.Health = 0;
            }
            if (sim.World.FindBuilding(id) is Building building)
            {
                building.Health = 0;
            }
        }
        sim.Run(1);
    }

    private static void AssertEnded(Simulation sim, bool victory)
    {
        Assert.True(sim.World.Finished);
        Assert.Equal(victory, sim.World.WinningTeam == sim.World.Players[0].Team);
    }

    [Fact]
    public void BankedCreditsWin()
    {
        Simulation sim = Missions.Custom(mission => mission with { Objectives = [Goal(ObjectiveType.Bank, 1500)] });
        sim.Run(2);
        Assert.False(sim.World.Finished);
        sim.World.Players[0].Cash = 1500;
        sim.Run(1);
        AssertEnded(sim, victory: true);
    }

    [Fact]
    public void HarvestingFillsADeliverObjective()
    {
        Simulation sim = Missions.Custom(mission => mission with { Objectives = [Goal(ObjectiveType.Deliver, 1200)] }, paint: rows =>
        {
            for (int y = 14; y < 18; y++)
            {
                rows[y].AsSpan(8, 6).Fill('c');
            }
        });
        for (int i = 0; i < 6000 && !sim.World.Finished; i++)
        {
            sim.Run(1);
        }
        AssertEnded(sim, victory: true);
    }

    [Fact]
    public void OptionalObjectivesDoNotDecideTheMission()
    {
        Simulation sim = Missions.Custom(mission => WithEnemy(mission, mission.Seats[1] with
        {
            Units = [new MissionUnits { Unit = "trooper", Count = 2, Tag = "squad" }],
        }) with { Objectives = [Goal(ObjectiveType.Survive, 40), Goal(ObjectiveType.Destroy, 2, "squad", bonus: 500)] });
        sim.Run(39);
        Assert.False(sim.World.Finished);
        sim.Run(1);
        AssertEnded(sim, victory: true);
        Assert.Equal(ObjectiveStatus.Open, Status(sim, 1));
    }

    [Fact]
    public void DestroyCountsTagsAndTagGroups()
    {
        Simulation sim = Missions.Custom(mission => WithEnemy(mission, mission.Seats[1] with
        {
            Buildings =
            [
                new MissionBuildings { Building = "silo", Count = 2, Tag = "store/1" },
                new MissionBuildings { Building = "silo", Count = 1, Tag = "store/2" },
            ],
        }) with { Objectives = [Goal(ObjectiveType.Destroy, 1, "store/2"), Goal(ObjectiveType.Destroy, 3, "store")] });
        Kill(sim, "store/1");
        Assert.Equal([ObjectiveStatus.Open, ObjectiveStatus.Open], [Status(sim, 0), Status(sim, 1)]);
        Assert.Equal(2, sim.World.Scenario.Objectives[1].Progress);
        Kill(sim, "store/2");
        AssertEnded(sim, victory: true);
    }

    [Fact]
    public void DestroyedHarvestersCountAlsoWhenTheyAreReplaced()
    {
        Simulation sim = Missions.Custom(mission => WithEnemy(mission, mission.Seats[1] with
        {
            Buildings = [new MissionBuildings { Building = "refinery" }], ReliefHarvesters = 1,
        }) with { Objectives = [Goal(ObjectiveType.Destroy, 2, unit: "harvester", seat: 1)] });
        for (int loss = 1; loss <= 2; loss++)
        {
            Unit harvester = Assert.Single(sim.World.Units, unit => unit.Owner == 1 && unit.Def.IsHarvester);
            sim.Run(1);
            harvester.Health = 0;
            sim.Run(1);
            Assert.Equal(loss, sim.World.Scenario.Objectives[0].Progress);
            if (loss == 1)
            {
                sim.Run(1210);
            }
        }
        AssertEnded(sim, victory: true);
    }

    [Fact]
    public void AnEngineerCanTakeANeutralBuilding()
    {
        Simulation sim = Missions.Custom(mission => mission with
        {
            Seats =
            [
                mission.Seats[0] with { Units = [new MissionUnits { Unit = "engineer", At = "middle" }, new MissionUnits { Unit = "trooper", Count = 3, At = "middle" }] },
                mission.Seats[1],
                new MissionSeat
                {
                    Controller = MissionController.Neutral, Faction = "halcyon", Team = 9, Start = "middle",
                    Buildings = [new MissionBuildings { Building = "research_center", Tag = "house" }],
                },
            ],
            Objectives = [Goal(ObjectiveType.Capture, target: "house")],
            Failures = [new MissionFailure { Type = FailureType.Lose, Target = "house" }],
        });
        int house = sim.World.Scenario.TagIds("house").Single();
        sim.Run(100);
        Assert.Equal(sim.World.FindBuilding(house)!.MaxHealth, sim.World.FindBuilding(house)!.Health);

        Unit engineer = sim.World.Units.Single(unit => unit.Def.CanCapture);
        sim.Step([GameCommand.Units(CommandType.Capture, 0, [engineer.Id], target: house)]);
        sim.Run(200);
        AssertEnded(sim, victory: true);
    }

    [Fact]
    public void ReachWaitsForEarlierObjectivesAndOnlyCountsTheTag()
    {
        Simulation sim = Missions.Custom(mission => mission with
        {
            Seats =
            [
                mission.Seats[0] with { Units = [new MissionUnits { Unit = "scout", At = "middle", Tag = "guide" }, new MissionUnits { Unit = "scout", At = "b" }] },
                mission.Seats[1],
            ],
            Zones = [new MissionZone { Id = "middle", At = "middle", Radius = 3 }, new MissionZone { Id = "b", At = "b", Radius = 3 }],
            Objectives =
            [
                Goal(ObjectiveType.Reach, target: "guide", zone: "b", after: [1]),
                Goal(ObjectiveType.Reach, target: "guide", zone: "middle"),
            ],
        });
        sim.Run(1);
        Assert.Equal([ObjectiveStatus.Open, ObjectiveStatus.Done], [Status(sim, 0), Status(sim, 1)]);
        sim.Run(5);
        Assert.Equal(ObjectiveStatus.Open, Status(sim, 0));
        sim.Step([GameCommand.Units(CommandType.Move, 0, sim.World.Scenario.TagIds("guide"), 40, 8)]);
        sim.Run(300);
        AssertEnded(sim, victory: true);
    }

    [Fact]
    public void HoldStopsWhileAnEnemyIsThereAndKeepsItsProgress()
    {
        Simulation sim = Missions.Custom(mission => WithEnemy(mission, mission.Seats[1] with
        {
            Units = [new MissionUnits { Unit = "engineer", At = "middle", Tag = "intruder" }],
        }) with
        {
            Seats =
            [
                mission.Seats[0] with { Units = [new MissionUnits { Unit = "engineer", At = "middle" }] },
                mission.Seats[1] with { Units = [new MissionUnits { Unit = "engineer", At = "middle", Tag = "intruder" }] },
            ],
            Zones = [new MissionZone { Id = "middle", At = "middle", Radius = 5 }],
            Objectives = [Goal(ObjectiveType.Hold, 50, zone: "middle")],
        });
        sim.Run(30);
        Assert.Equal(0, sim.World.Scenario.Objectives[0].Progress);
        Kill(sim, "intruder");
        sim.Run(20);
        Assert.Equal(21, sim.World.Scenario.Objectives[0].Progress);
        sim.Run(29);
        AssertEnded(sim, victory: true);
    }

    [Fact]
    public void LosingAHarvesterFailsTheCarefulObjective()
    {
        Simulation careful = Missions.Custom(mission => mission with { Objectives = [Goal(ObjectiveType.Survive, 30), Goal(ObjectiveType.NoLosses, unit: "harvester", bonus: 1)] });
        careful.Run(30);
        Assert.Equal(ObjectiveStatus.Done, Status(careful, 1));

        Simulation careless = Missions.Custom(mission => mission with { Objectives = [Goal(ObjectiveType.Survive, 30), Goal(ObjectiveType.NoLosses, unit: "harvester", bonus: 1)] });
        careless.Run(2);
        careless.World.Units.Single(unit => unit.Def.IsHarvester).Health = 0;
        careless.Run(28);
        AssertEnded(careless, victory: true);
        Assert.Equal(ObjectiveStatus.Failed, Status(careless, 1));
    }

    [Fact]
    public void TimeLimitEndsWithItsObjectiveAndShrinksWhenLeft()
    {
        MissionDef Limited(MissionDef mission) => WithEnemy(mission, mission.Seats[1] with
        {
            Units = [new MissionUnits { Unit = "trooper", Tag = "target" }],
        }) with
        {
            Objectives = [Goal(ObjectiveType.Destroy, target: "target"), Goal(ObjectiveType.Survive, 500)],
            Failures = [new MissionFailure { Type = FailureType.Time, Amount = 100, IfLeft = -20, Until = 0 }],
        };
        Simulation late = Missions.Custom(Limited);
        late.Run(100);
        AssertEnded(late, victory: false);

        Simulation inTime = Missions.Custom(Limited);
        Kill(inTime, "target");
        inTime.Run(200);
        Assert.False(inTime.World.Finished);

        Simulation leftTwice = Missions.Custom(Limited, step: 6);
        leftTwice.Run(59);
        Assert.False(leftTwice.World.Finished);
        leftTwice.Run(1);
        AssertEnded(leftTwice, victory: false);
    }

    [Fact]
    public void RivalAndLostTargetEndTheMission()
    {
        Simulation rival = Missions.Custom(mission => mission with { Failures = [new MissionFailure { Type = FailureType.Rival, Seat = 1, Amount = 100 }] });
        rival.Run(1);
        Assert.False(rival.World.Finished);
        rival.World.Players[1].Stats.CreditsHarvested = 100;
        rival.Run(1);
        AssertEnded(rival, victory: false);

        Simulation lost = Missions.Custom(mission => mission with
        {
            Seats = [mission.Seats[0] with { Buildings = [new MissionBuildings { Building = "radar", Tag = "relay" }] }, mission.Seats[1]],
            Failures = [new MissionFailure { Type = FailureType.Lose, Target = "relay" }],
        });
        lost.Run(1);
        Assert.False(lost.World.Finished);
        Kill(lost, "relay");
        AssertEnded(lost, victory: false);
    }

    [Fact]
    public void WithoutABaseTheLastUnitDecides()
    {
        Simulation sim = Missions.Custom(mission => mission with
        {
            Seats = [mission.Seats[0] with { Base = "", Units = [new MissionUnits { Unit = "trooper", Count = 2, Tag = "squad" }] }, mission.Seats[1]],
        });
        Kill(sim, "squad", 1);
        Assert.False(sim.World.Finished);
        Kill(sim, "squad");
        AssertEnded(sim, victory: false);
    }

    [Fact]
    public void LosingTheWholeBaseLosesTheMission()
    {
        Simulation sim = Missions.Custom(mission => mission);
        sim.Run(1);
        sim.World.Buildings.ForEach(building => building.Health = 0);
        sim.Run(1);
        AssertEnded(sim, victory: false);
    }

    [Fact]
    public void AnEnemyThatArrivesLateIsNotDefeatedBefore()
    {
        Simulation sim = Missions.Custom(mission => WithEnemy(mission, mission.Seats[1] with { Controller = MissionController.AiEasy }) with
        {
            Objectives = [Goal(ObjectiveType.DestroyAll, seat: 1)],
            Triggers =
            [
                new MissionTrigger
                {
                    When = new MissionCondition { Type = ConditionType.Time, Amount = 50 },
                    Spawn = [new MissionSpawn { Seat = 1, Units = new MissionUnits { Unit = "base_crawler" } }],
                },
            ],
        });
        sim.Run(49);
        Assert.False(sim.World.Finished);
        Assert.False(sim.World.Players[1].Eliminated);
        sim.Run(400);
        Assert.False(sim.World.Finished);
        Assert.Contains(sim.World.Buildings, building => building.Owner == 1);
        foreach (Building building in sim.World.Buildings.Where(building => building.Owner == 1))
        {
            building.Health = 0;
        }
        sim.Run(1);
        AssertEnded(sim, victory: true);
    }

    [Fact]
    public void TriggersFireOnceAndSendMessages()
    {
        Simulation sim = Missions.Custom(mission => mission with
        {
            Triggers =
            [
                new MissionTrigger { When = new MissionCondition { Type = ConditionType.Time, Amount = 10 } },
                new MissionTrigger { When = new MissionCondition { Type = ConditionType.Lost, Seat = 0, Unit = "harvester" } },
                new MissionTrigger { When = new MissionCondition { Type = ConditionType.Time, Amount = 20 }, Message = false },
            ],
        });
        var messages = new List<int>();
        for (int i = 0; i < 40; i++)
        {
            if (i == 25)
            {
                sim.World.Units.Single(unit => unit.Def.IsHarvester).Health = 0;
            }
            sim.Run(1);
            messages.AddRange(sim.Events.Where(item => item.Type == SimEventType.MissionMessage).Select(item => item.TypeIndex));
        }
        Assert.Equal([0, 1], messages);
        Assert.Equal([1, 1, 1], sim.World.Scenario.Fired);
    }

    [Fact]
    public void WavesGrowTakeTurnsAndAttack()
    {
        Simulation sim = Missions.Custom(mission => mission with
        {
            Waves =
            [
                new MissionWaves
                {
                    Seat = 1, First = 20, Every = 40, Size = 2, Growth = 2, MaxSize = 5, From = ["b", "c"], To = "a", Units = ["trooper", "scout"],
                },
            ],
        });
        sim.Run(19);
        Assert.DoesNotContain(sim.World.Units, unit => unit.Owner == 1);
        sim.Run(1);
        Unit[] first = [.. sim.World.Units.Where(unit => unit.Owner == 1)];
        Assert.Equal(["scout", "trooper"], first.Select(unit => unit.Def.Id).Order());
        Assert.All(first, unit => Assert.Equal(UnitOrder.AttackMove, unit.Order));
        Assert.All(first, unit => Assert.True(sim.World.CellX(unit.Cell) > 30 && sim.World.CellY(unit.Cell) < 20));
        sim.Run(40);
        Assert.Equal(4, sim.World.Units.Count(unit => unit.Owner == 1 && !first.Contains(unit) && sim.World.CellY(unit.Cell) > 30));
        sim.Run(40);
        Assert.Equal(3, sim.World.Scenario.WavesSent[0]);
        Assert.Equal(11, sim.World.NextId - sim.World.Units.Where(unit => unit.Owner == 1).Min(unit => unit.Id));
    }

    [Fact]
    public void ALockedPalaceOnlyChargesAfterItsTrigger()
    {
        Simulation sim = Missions.Custom(mission => WithEnemy(mission, mission.Seats[1] with
        {
            PalaceLocked = true,
            Buildings = [new MissionBuildings { Building = "palace" }, new MissionBuildings { Building = "power_plant", Count = 2 }],
        }) with { Triggers = [new MissionTrigger { When = new MissionCondition { Type = ConditionType.Time, Amount = 100 }, UnlockPalaceSeat = 1 }] });
        sim.Run(99);
        Assert.Equal(0, sim.World.Players[1].PalaceCharge);
        sim.Run(5);
        Assert.Equal(sim.World.Players[1].Faction.PalacePower.ChargeTicks, sim.World.Players[1].PalaceCharge);
    }

    [Fact]
    public void AnEarlyMissionReplacesTheOnlyHarvester()
    {
        Simulation sim = Missions.Custom(mission => mission);
        sim.Run(1);
        sim.World.Units.Single(unit => unit.Def.IsHarvester).Health = 0;
        sim.Run(1190);
        Assert.DoesNotContain(sim.World.Units, unit => unit.Def.IsHarvester);
        sim.Run(20);
        Assert.Single(sim.World.Units, unit => unit.Def.IsHarvester);
    }

    [Fact]
    public void OnlyTheTechnologyOfTheStepCanBeBuilt()
    {
        Simulation sim = Missions.Start("halcyon_01@1");
        Assert.True(sim.IsUnlocked(0, sim.Data.Building("silo")));
        Assert.False(sim.IsUnlocked(0, sim.Data.Building("light_factory")));
        Assert.True(Missions.Start("korrath_03@2").IsUnlocked(0, sim.Data.Building("light_factory")));
    }

    [Fact]
    public void BonusCreditsAndLeftRegionsChangeTheStart()
    {
        Assert.Equal(3000 + 750, Missions.Start("halcyon_04@4", bonus: 750).World.Players[0].Cash);
        int early = Missions.Start("halcyon_04@4").World.Players[1].Cash;
        Assert.Equal(early + 3000, Missions.Start("halcyon_04@6").World.Players[1].Cash);
        Assert.Equal(5000, Missions.Start("halcyon_05@6").World.Players[1].Stats.CreditsHarvested);
    }

    [Theory]
    [InlineData("halcyon_03@3")]
    [InlineData("halcyon_09@9")]
    [InlineData("sirocco_06@5")]
    [InlineData("korrath_09@9")]
    public void ASavedMissionContinuesExactly(string key)
    {
        Simulation original = Missions.Start(key);
        original.Run(5000);
        Simulation loaded = Simulation.Load(original.Data, original.Map, original.Settings, original.Save(), original.Mission);
        Assert.Equal(original.Checksum(), loaded.Checksum());
        for (int i = 0; i < 1500; i++)
        {
            original.Step([]);
            loaded.Step([]);
        }
        Assert.Equal(original.Checksum(), loaded.Checksum());
    }

    [Fact]
    public void AMatchWithoutItsMissionIsRefused()
    {
        Simulation sim = Missions.Start("halcyon_01@1");
        Assert.Throws<InvalidDataException>(() => new Simulation(sim.Data, sim.Map, sim.Settings));
    }
}
