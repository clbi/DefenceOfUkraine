using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

public class EconomyTests
{
    private static MapData FieldMap() => TestWorld.FlatMap(paint: rows =>
    {
        for (int y = 18; y < 24; y++)
        {
            for (int x = 26; x < 32; x++)
            {
                rows[y][x] = 'c';
            }
        }
    });

    [Fact]
    public void HarvesterWorksByItself()
    {
        Simulation sim = TestActions.Empty(FieldMap());
        sim.Building(0, "refinery", 14, 18);
        Unit harvester = sim.Unit(0, "harvester", 18, 22);
        sim.Order(CommandType.Harvest, harvester, 28, 20);
        Player player = sim.World.Players[0];
        int before = sim.World.Crystal.Sum();
        sim.RunUntil(() => player.Stats.CreditsHarvested >= 700, 2500);
        Assert.Equal(700, player.Stored);
        Assert.InRange(before - sim.World.Crystal.Sum(), 500, 1000);
        sim.RunUntil(() => harvester.HarvestPhase == HarvestPhase.Harvesting, 600);
    }

    /// <summary>Half the bases on a symmetric map have their crystal above them, and the others below.</summary>
    [Fact]
    public void CrystalAboveTheRefineryIsWorthAsMuchAsBelow()
    {
        int above = HarvestedWithFieldAt(14, 30), below = HarvestedWithFieldAt(42, 31);
        Assert.InRange(above, below * 95 / 100, below * 105 / 100);

        static int HarvestedWithFieldAt(int top, int harvesterY)
        {
            Simulation sim = TestActions.Empty(TestWorld.FlatMap(64, paint: rows =>
            {
                for (int y = top; y < top + 6; y++)
                {
                    for (int x = 28; x < 34; x++)
                    {
                        rows[y][x] = 'c';
                    }
                }
            }));
            sim.World.Players[0].StorageCapacity = 100000;
            for (int i = 0; i < 8; i++)
            {
                sim.Building(0, "silo", 4 + 3 * i, 30);
            }
            sim.Building(0, "refinery", 30, 30);
            Unit harvester = sim.Unit(0, "harvester", 28, harvesterY);
            sim.Order(CommandType.Harvest, harvester, 31, top + 3);
            sim.Run(12000);
            return sim.World.Players[0].Stats.CreditsHarvested;
        }
    }

    [Fact]
    public void FullStoreMakesTheHarvesterWaitAndASiloHelps()
    {
        Simulation sim = TestActions.Empty(FieldMap());
        sim.Building(0, "power_plant", 8, 8);
        sim.Building(0, "refinery", 14, 18);
        Unit harvester = sim.Unit(0, "harvester", 18, 21);
        harvester.Cargo = 700;
        Player player = sim.World.Players[0];
        player.Stored = player.StorageCapacity - 100;
        sim.Order(CommandType.ReturnCargo, harvester);
        sim.RunUntil(() => player.Stored == player.StorageCapacity, 400);
        sim.Run(100);
        Assert.Equal(600, harvester.Cargo);
        int capacity = player.StorageCapacity;
        sim.Building(0, "silo", 11, 11);
        sim.RunUntil(() => harvester.Cargo == 0, 400);
        Assert.True(player.StorageCapacity > capacity);
    }

    [Fact]
    public void StartingCreditsAreNotLimitedByStorage()
    {
        Simulation sim = TestActions.Empty();
        Assert.Equal(5000, sim.World.Players[0].Credits);
        Assert.True(sim.World.Players[0].StorageCapacity < 5000);
    }

    [Fact]
    public void LosingStorageLosesTheCreditsInIt()
    {
        Simulation sim = TestActions.Empty();
        Building silo = sim.Building(0, "silo", 11, 11);
        Player player = sim.World.Players[0];
        player.Stored = player.StorageCapacity;
        sim.Combat.Destroy(silo, 1);
        sim.Step([]);
        Assert.Equal(sim.Data.Rules.Economy.BaseStorage, player.Stored);
    }

    [Fact]
    public void CrystalGrowsBackSlowlyUpToItsLimit()
    {
        Simulation sim = TestActions.Empty(FieldMap());
        int cell = sim.World.CellOf(28, 20);
        CrystalRules rules = sim.Data.Rules.Crystal;
        sim.World.Crystal[cell] = 0;
        sim.World.Crystal[cell + 1] = rules.AmountPerTile - 1;
        sim.Run(rules.RegrowIntervalTicks);
        Assert.Equal(rules.RegrowAmount, sim.World.Crystal[cell]);
        Assert.Equal(rules.AmountPerTile, sim.World.Crystal[cell + 1]);
        Assert.Equal(0, sim.World.Crystal[sim.World.CellOf(5, 5)]);
    }

    [Fact]
    public void ManyHarvestersShareOneRefinery()
    {
        Simulation sim = TestActions.Empty(FieldMap());
        sim.World.Players[0].StorageCapacity = 100000;
        sim.Building(0, "refinery", 14, 18);
        for (int i = 0; i < 8; i++)
        {
            sim.Building(0, "silo", 4 + 2 * i, 30);
        }
        Unit[] harvesters = [.. Enumerable.Range(0, 6).Select(i => sim.Unit(0, "harvester", 18 + i, 26))];
        sim.Do(GameCommand.Units(CommandType.Harvest, 0, harvesters.Select(h => h.Id), 28, 20));
        sim.RunUntil(() => sim.World.Players[0].Stats.CreditsHarvested >= 700 * 9, 6000);
    }

    [Fact]
    public void SkyliftCarriesHarvester()
    {
        MapData map = TestWorld.FlatMap(96, paint: rows => rows[20][80] = 'C');
        Simulation sim = TestActions.Empty(map);
        sim.Building(0, "refinery", 14, 18);
        Unit harvester = sim.Unit(0, "harvester", 18, 22);
        Unit lift = sim.Unit(0, "skylift", 14, 24);
        sim.Order(CommandType.Harvest, harvester, 80, 20);
        sim.RunUntil(() => harvester.IsCarried, 200);
        int trip = sim.RunUntil(() => harvester.HarvestPhase == HarvestPhase.Harvesting, 600);
        Assert.InRange(trip, 1, 400);
        Assert.Equal(0, lift.PassengerId);
        sim.RunUntil(() => sim.World.Players[0].Stats.CreditsHarvested >= 700, 2500);
    }
}
