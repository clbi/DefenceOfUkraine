using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.Scenario;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests.Scenario;

/// <summary>Checks the real campaign files, so that a typing error shows up here and not in the middle of a mission.</summary>
public class CampaignDataTests
{
    public static TheoryData<string> AllMissions() =>
        [.. Missions.Sandbreaker.Missions.Concat(Missions.Ukraine.Missions).Select(mission => mission.Key)];

    [Theory]
    [MemberData(nameof(AllMissions))]
    public void MissionStartsAsWritten(string key)
    {
        Simulation sim = Missions.Start(key);
        Mission mission = sim.Mission!;
        World world = sim.World;

        for (int seat = 0; seat < mission.Def.Seats.Count; seat++)
        {
            MissionSeat def = mission.Def.Seats[seat];
            int left = mission.Left;
            int buildings = (def.Base.Length > 0 ? mission.BaseBuildings(def.Base).Count : 0)
                + def.Buildings.Where(entry => entry.To.Length == 0).Sum(entry => entry.Count + entry.IfLeft * left);
            Assert.Equal(buildings, world.Buildings.Count(item => item.Owner == seat && item.Def.Role != BuildingRole.Wall));
            Assert.All(def.Buildings.Where(entry => entry.To.Length > 0), entry => Assert.NotEmpty(world.Scenario.TagIds(entry.Tag)));
            int refineries = world.Buildings.Count(item => item.Owner == seat && item.Def.Role == BuildingRole.Refinery);
            Assert.Equal(def.Units.Sum(entry => entry.Count + entry.IfLeft * left) + refineries, world.Units.Count(item => item.Owner == seat));
            if (def.Base.Length > 0 || world.Buildings.Any(item => item.Owner == seat && item.Def.Role == BuildingRole.Turret))
            {
                Assert.False(world.Players[seat].LowPower, $"seat {seat} starts without enough power");
            }
        }

        // Nothing may be decided from the start.
        sim.Run(2);
        Assert.False(world.Finished);
        Assert.All(world.Scenario.Objectives, objective => Assert.Equal(ObjectiveStatus.Open, objective.Status));
    }

    [Theory]
    [MemberData(nameof(AllMissions))]
    public void EveryTextExists(string key)
    {
        Mission mission = Missions.Mission(key);
        IReadOnlyDictionary<string, string> texts = Missions.GameOf(key).Texts;
        string[] fields = ["title", "card", "briefing", "victory",
            .. mission.Def.Objectives.Select((_, index) => $"objective.{index + 1}"),
            .. mission.Def.Triggers.Select((trigger, index) => (trigger, index)).Where(item => item.trigger.Message).Select(item => $"event.{item.index + 1}")];
        Assert.All(fields, field => Assert.Contains(mission.TextKey(field), texts));
        Assert.DoesNotContain(mission.TextKey($"event.{mission.Def.Triggers.Count(trigger => trigger.Message) + 1}"), texts);
        Assert.DoesNotContain(mission.TextKey($"objective.{mission.Def.Objectives.Count + 1}"), texts);
        Assert.Contains($"campaign.region.{mission.Region.Id}", texts);
    }

    [Fact]
    public void EveryCampaignHasItsStory()
    {
        foreach (GameCampaign game in new[] { Missions.Sandbreaker, Missions.Ukraine })
        {
            Assert.Contains("campaign.intro", game.Texts);
            Assert.All(game.Campaign.Regions, region => Assert.Contains($"campaign.region.{region.Id}", game.Texts));
            foreach (string faction in game.Campaign.Factions)
            {
                string[] fields = [$"campaign.ui.{faction}.summary", $"campaign.{faction}.advisor", $"campaign.{faction}.ending",
                    .. Enumerable.Range(1, CampaignData.StepCount).Select(step => $"campaign.{faction}.step.{step}"),
                    .. Enumerable.Range(1, 3).Select(number => $"campaign.{faction}.defeat.{number}")];
                Assert.All(fields, field => Assert.Contains(field, game.Texts));
            }
        }
    }

    /// <summary>Text and rules are written in different files, so the numbers must be compared.</summary>
    [Theory]
    [MemberData(nameof(AllMissions))]
    public void CreditGoalsMatchTheirTexts(string key)
    {
        Mission mission = Missions.Mission(key);
        IReadOnlyDictionary<string, string> texts = Missions.GameOf(key).Texts;
        for (int i = 0; i < mission.Def.Objectives.Count; i++)
        {
            MissionObjective objective = mission.Def.Objectives[i];
            if (objective.Type is ObjectiveType.Bank or ObjectiveType.Deliver)
            {
                Assert.Contains(objective.Amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), texts[mission.TextKey($"objective.{i + 1}")]);
            }
            if (objective.Type is ObjectiveType.Survive or ObjectiveType.Hold)
            {
                Assert.Contains($"{objective.Amount / 1200} minutes", texts[mission.TextKey($"objective.{i + 1}")]);
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllMissions))]
    public void TheFieldsHoldTwiceTheHarvestGoal(string key)
    {
        Simulation sim = Missions.Start(key);
        int goal = sim.Mission!.Def.Objectives.Where(item => item.Type is ObjectiveType.Deliver or ObjectiveType.Bank).Sum(item => item.Amount)
            + sim.Mission.Def.Failures.Where(item => item.Type == FailureType.Rival).Sum(item => item.Amount);
        Assert.True(sim.World.CrystalMax.Sum() >= goal * 2, $"{sim.World.CrystalMax.Sum()} is too little for {goal}");
    }

    [Theory]
    [MemberData(nameof(AllMissions))]
    public void VehiclesCanReachEveryObjective(string key)
    {
        Simulation sim = Missions.Start(key);
        World world = sim.World;
        Mission mission = sim.Mission!;
        TilePoint start = mission.Point(mission.Def.Seats[0].Start);
        bool[] reached = Reachable(world, world.CellOf(start.X, start.Y));

        foreach (Building building in world.Buildings)
        {
            Assert.True(reached[world.CellOf(building.TileX, building.TileY)], $"{building.Def.Id} at {building.TileX}, {building.TileY} is cut off");
        }
        foreach (MissionZone zone in mission.Def.Zones.Where(zone => zone.Id != "ridge"))
        {
            TilePoint at = mission.Point(zone.At);
            Assert.True(reached[world.CellOf(at.X, at.Y)], $"zone {zone.Id} is cut off");
        }
    }

    /// <summary>Everything that vehicles can cross, because walls and buildings can be destroyed.</summary>
    private static bool[] Reachable(World world, int from)
    {
        var reached = new bool[world.CellCount];
        var frontier = new Stack<int>([from]);
        reached[from] = true;
        while (frontier.TryPop(out int cell))
        {
            int x = world.CellX(cell), y = world.CellY(cell);
            foreach ((int nx, int ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
            {
                if (world.InBounds(nx, ny) && !reached[world.CellOf(nx, ny)] && world.Terrain[world.CellOf(nx, ny)] is not (Terrain.Mountain or Terrain.Water or Terrain.Forest or Terrain.Town))
                {
                    reached[world.CellOf(nx, ny)] = true;
                    frontier.Push(world.CellOf(nx, ny));
                }
            }
        }
        return reached;
    }

    [Fact]
    public void EveryFactionLearnsTheSameTechnology()
    {
        string[] specials = [.. TestWorld.Data.Factions.Select(faction => faction.SpecialUnit)];
        string[] expected = Learned("halcyon");
        Assert.Equal(expected, Learned("sirocco"));
        Assert.Equal(expected, Learned("korrath"));
        Assert.Equal(TestWorld.Data.Buildings.Count, TestWorld.Data.Buildings.Count(building => expected.Contains(building.Id)));

        string[] Learned(string faction)
        {
            string[] all = [.. Missions.Campaign.Technology[faction].SelectMany(ids => ids)];
            Assert.Equal(all.Length, all.Distinct().Count());
            Assert.Contains(TestWorld.Data.Faction(faction).SpecialUnit, all);
            Assert.All(all, id => Assert.True(TestWorld.Data.Units.Any(unit => unit.Id == id) || TestWorld.Data.Buildings.Any(building => building.Id == id), id));
            return [.. all.Except(specials).Order(StringComparer.Ordinal)];
        }
    }

    /// <summary>The two sides have units of their own, so each must learn all that is made for it.</summary>
    [Theory]
    [InlineData("ukraine")]
    [InlineData("russia")]
    public void BothSidesLearnAllTheirTechnology(string faction)
    {
        GameData data = Missions.Ukraine.Data;
        FactionDef side = data.Faction(faction);
        IEnumerable<string> expected = data.Units.Where(unit => unit.IsFor(side) && unit.ProducerDef is not null).Select(unit => unit.Id)
            .Concat(data.Buildings.Where(building => building.IsFor(side)).Select(building => building.Id));
        Assert.Equal(expected.Order(StringComparer.Ordinal),
            Missions.Ukraine.Campaign.Technology[faction].SelectMany(ids => ids).Order(StringComparer.Ordinal));
    }

    /// <summary>The tech tree of the balance data must never make a newly unlocked item impossible to build.</summary>
    [Fact]
    public void NewTechnologyCanBeBuiltAtOnce()
    {
        foreach (GameCampaign game in new[] { Missions.Sandbreaker, Missions.Ukraine })
        {
            foreach ((string faction, IReadOnlyList<IReadOnlyList<string>> steps) in game.Campaign.Technology)
            {
                for (int step = 1; step <= CampaignData.StepCount; step++)
                {
                    string[] known = [.. steps.Take(step).SelectMany(ids => ids)];
                    foreach (string id in known)
                    {
                        UnitDef? unit = game.Data.Units.FirstOrDefault(item => item.Id == id);
                        // The refinery brings the first harvester. More of them need a heavy factory.
                        IEnumerable<string> needs = unit is null ? game.Data.Building(id).Requires
                            : unit.IsHarvester ? [] : [unit.ProducedAt!, .. unit.Requires];
                        Assert.All(needs, need => Assert.True(known.Contains(need), $"{faction} step {step}: {id} needs {need}"));
                    }
                }
            }
        }
    }

    [Fact]
    public void EveryRegionOnOfferTouchesLandAlreadyHeld()
    {
        CampaignData campaign = Missions.Campaign;
        foreach (string faction in campaign.Factions)
        {
            for (int number = 1; number <= CampaignData.StepCount; number++)
            {
                CampaignRegion region = campaign.Region(campaign.MissionDef(faction, number).Region);
                IEnumerable<CampaignRegion> held = Enumerable.Range(1, campaign.FirstStep(number) - 1)
                    .Select(other => campaign.Region(campaign.MissionDef(faction, other).Region)).Append(campaign.Home(faction));
                Assert.True(held.Any(region.Touches), $"{faction} mission {number}");
            }
        }
    }
}
