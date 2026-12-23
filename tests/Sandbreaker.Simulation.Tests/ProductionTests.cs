using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

public class ProductionTests
{
    private static Simulation WithBase()
    {
        Simulation sim = TestActions.Empty();
        sim.Building(0, "fabrication_hub", 10, 10);
        return sim;
    }

    [Fact]
    public void CrawlerDeploysIntoAHub()
    {
        Simulation sim = TestWorld.Create();
        Unit crawler = sim.World.Units.First(unit => unit.Owner == 0 && unit.Def.DeployDef is not null);
        // One order is enough, although the escort stands in the way at the start.
        Assert.True(sim.Order(CommandType.Deploy, crawler));
        sim.RunUntil(() => sim.World.Buildings.Count > 0, 100);
        Building hub = Assert.Single(sim.World.Buildings);
        Assert.Equal(BuildingRole.FabricationHub, hub.Def.Role);
        Assert.Equal(0, hub.UnsupportedTiles);
        Assert.Null(sim.World.FindUnit(crawler.Id));
    }

    [Fact]
    public void TechTreeUnlocksStepByStep()
    {
        Simulation sim = WithBase();
        Assert.True(sim.IsUnlocked(0, sim.Data.Building("power_plant")));
        Assert.False(sim.IsUnlocked(0, sim.Data.Building("refinery")));
        Assert.False(sim.QueueBuilding(0, "refinery"));
        Building plant = sim.Building(0, "power_plant", 14, 10);
        Assert.True(sim.QueueBuilding(0, "refinery"));
        sim.Combat.Destroy(plant, 1);
        sim.Step([]);
        Assert.False(sim.IsUnlocked(0, sim.Data.Building("refinery")));
        Assert.False(sim.QueueBuilding(0, "fabrication_hub"));
        Assert.False(sim.IsUnlocked(1, sim.Data.Building("power_plant")));
    }

    [Fact]
    public void SpecialUnitsBelongToOneFaction()
    {
        Simulation sim = WithBase();
        foreach (string id in new[] { "heavy_factory", "research_center" })
        {
            sim.Building(0, id, id == "heavy_factory" ? 14 : 18, 10);
        }
        string own = sim.World.Players[0].Faction.SpecialUnit;
        Assert.All(sim.Data.Factions, faction =>
            Assert.Equal(faction.SpecialUnit == own, sim.IsUnlocked(0, sim.Data.Unit(faction.SpecialUnit))));
    }

    [Fact]
    public void BuildingIsPaidBuiltAndPlaced()
    {
        Simulation sim = WithBase();
        BuildingDef def = sim.Data.Building("power_plant");
        sim.QueueBuilding(0, "power_plant");
        ProductionQueue queue = sim.QueueOf(0, sim.Data.Building("fabrication_hub"));
        Assert.False(sim.Place(0, "power_plant", 14, 10));
        int ticks = sim.RunUntil(() => queue.Ready, def.BuildTicks + 5);
        Assert.InRange(ticks, def.BuildTicks - 5, def.BuildTicks + 5);
        Assert.Equal(5000 - def.Cost, sim.World.Players[0].Credits);
        Assert.False(sim.Place(0, "power_plant", 30, 30));
        Assert.True(sim.Place(0, "power_plant", 14, 10));
        Assert.Contains(sim.World.Buildings, b => b.Def == def && b.UnsupportedTiles == 4);
        Assert.Empty(queue.Items);
    }

    [Fact]
    public void PlacementNeedsFreeRockNearTheBase()
    {
        MapData map = TestWorld.FlatMap(paint: rows => rows[10][14] = '.');
        Simulation sim = TestActions.Empty(map);
        sim.Building(0, "fabrication_hub", 10, 10);
        sim.Run(5);
        BuildingDef plant = sim.Data.Building("power_plant");
        Assert.False(sim.CanPlace(0, plant, 14, 10));
        Assert.False(sim.CanPlace(0, plant, 11, 11));
        Assert.True(sim.CanPlace(0, plant, 13, 11));
        Assert.False(sim.CanPlace(0, plant, -1, 11));
        Assert.False(sim.CanPlace(1, plant, 13, 11));
        sim.Unit(0, "trooper", 13, 12);
        Assert.False(sim.CanPlace(0, plant, 13, 11));
    }

    [Fact]
    public void ProductionStopsWithoutCreditsAndCancelRefunds()
    {
        Simulation sim = WithBase();
        Player player = sim.World.Players[0];
        player.Cash = 100;
        sim.QueueBuilding(0, "power_plant");
        sim.Run(400);
        ProductionQueue queue = sim.QueueOf(0, sim.Data.Building("fabrication_hub"));
        Assert.True(queue.Starved);
        Assert.False(queue.Ready);
        Assert.InRange(player.Credits, 0, 1);
        sim.Do(GameCommand.Production(CommandType.CancelBuilding, 0, sim.Data.Building("power_plant").Index));
        Assert.Equal(100, player.Credits);
        Assert.Empty(queue.Items);
    }

    [Fact]
    public void LowPowerSlowsProduction()
    {
        int[] ticks = new int[2];
        for (int i = 0; i < 2; i++)
        {
            Simulation sim = WithBase();
            sim.Building(0, "barracks", 14, 10);
            if (i == 1)
            {
                sim.Building(0, "radar", 14, 14);
                sim.Building(0, "radar", 17, 14);
                sim.Building(0, "radar", 20, 14);
            }
            else
            {
                sim.Building(0, "power_plant", 17, 10);
            }
            Assert.Equal(i == 1, sim.World.Players[0].LowPower);
            sim.QueueUnit(0, "trooper");
            ticks[i] = sim.RunUntil(() => sim.World.Players[0].Stats.UnitsBuilt == 1, 1000);
        }
        Assert.InRange(ticks[1], ticks[0] * 2 - 4, ticks[0] * 2 + 4);
    }

    [Fact]
    public void SecondFactorySpeedsUpProduction()
    {
        Simulation sim = WithBase();
        sim.Building(0, "power_plant", 17, 10);
        sim.Building(0, "barracks", 14, 10);
        int one = sim.BuildTicksOf(0, sim.Data.Unit("trooper"));
        sim.Building(0, "barracks", 14, 14);
        Assert.True(sim.BuildTicksOf(0, sim.Data.Unit("trooper")) < one);
    }

    [Fact]
    public void EachBarracksAddsPlacesToTheQueue()
    {
        Simulation sim = WithBase();
        sim.World.Players[0].Cash = 0;
        sim.Building(0, "barracks", 14, 10);
        BuildingDef def = sim.Data.Building("barracks");
        ProductionQueue queue = sim.QueueOf(0, def);
        int places = sim.Data.Rules.Construction.QueueLimit;
        Fill(places);

        Building second = sim.Building(0, "barracks", 14, 14);
        Assert.Equal(places * 2, sim.QueueLimitOf(0, def));
        Fill(places * 2);

        // Nothing already ordered is lost with the building, but there is no room for more.
        sim.Combat.Destroy(second, 1);
        sim.Step([]);
        Assert.Equal(places, sim.QueueLimitOf(0, def));
        Assert.Equal(places * 2, queue.Items.Count);
        Assert.False(sim.QueueUnit(0, "trooper"));

        void Fill(int count)
        {
            while (queue.Items.Count < count)
            {
                Assert.True(sim.QueueUnit(0, "trooper"));
            }
            Assert.False(sim.QueueUnit(0, "trooper"));
        }
    }

    [Fact]
    public void UnitsGoToTheRallyPoint()
    {
        Simulation sim = WithBase();
        Building barracks = sim.Building(0, "barracks", 14, 10);
        sim.Do(GameCommand.Building(CommandType.SetRally, 0, barracks.Id, 25, 25));
        sim.QueueUnit(0, "trooper");
        sim.RunUntil(() => sim.World.Units.Any(u => u.Owner == 0 && u.Tile(sim) == (25, 25)), 900);
    }

    [Fact]
    public void BuildingsOfAKindShareTheRallyPoint()
    {
        Simulation sim = WithBase();
        Building first = sim.Building(0, "barracks", 14, 10);
        Building second = sim.Building(0, "barracks", 18, 10);
        Building enemy = sim.Building(1, "barracks", 30, 30);
        Assert.True(first.Primary);

        // The units come out of the first one, but the player sets the point on the second.
        sim.Do(GameCommand.Building(CommandType.SetRally, 0, second.Id, 25, 25));
        sim.QueueUnit(0, "trooper");
        sim.RunUntil(() => sim.World.Units.Any(u => u.Owner == 0 && u.Tile(sim) == (25, 25)), 900);

        Building third = sim.Building(0, "barracks", 14, 16);
        Assert.Equal(second.RallyCell, third.RallyCell);
        Assert.Equal(-1, enemy.RallyCell);
        sim.Production.Capture(enemy, 0);
        Assert.Equal(second.RallyCell, enemy.RallyCell);
        sim.Production.Capture(second, 1);
        Assert.Equal(-1, second.RallyCell);
    }

    [Fact]
    public void BuildingsWithoutFoundationDecayToALimit()
    {
        Simulation sim = TestActions.Empty();
        Building weak = sim.Building(0, "barracks", 10, 10, foundation: false);
        Building solid = sim.Building(0, "barracks", 14, 10);
        sim.Run(sim.Data.Rules.Foundation.DecayIntervalTicks * 200);
        Assert.Equal(solid.MaxHealth, solid.Health);
        Assert.Equal(weak.MaxHealth * sim.Data.Rules.Foundation.MinHealthPercent / 100, weak.Health);
    }

    [Fact]
    public void RepairCostsCredits()
    {
        Simulation sim = TestActions.Empty();
        Building barracks = sim.Building(0, "barracks", 10, 10);
        barracks.Health /= 2;
        int before = sim.World.Players[0].Credits;
        sim.Do(GameCommand.Building(CommandType.ToggleRepair, 0, barracks.Id));
        sim.RunUntil(() => barracks.Health == barracks.MaxHealth, 2000);
        Assert.InRange(before - sim.World.Players[0].Credits, 1, barracks.Def.Cost / 2);
        Assert.False(barracks.Repairing);
    }

    [Fact]
    public void RepairPadHealsVehicles()
    {
        Simulation sim = TestActions.Empty();
        sim.Building(0, "power_plant", 6, 6);
        sim.Building(0, "repair_pad", 10, 10);
        Unit tank = sim.Unit(0, "battle_tank", 20, 20);
        tank.Health = 50;
        Assert.True(sim.Order(CommandType.Repair, tank));
        sim.RunUntil(() => tank.Health == tank.MaxHealth, 2000);
    }

    [Fact]
    public void SpaceportDeliversForAVaryingPrice()
    {
        Simulation sim = TestActions.Empty();
        sim.Building(0, "spaceport", 10, 10);
        UnitDef tank = sim.Data.Unit("battle_tank");
        int price = sim.SpaceportPrice(0, tank);
        Assert.True(sim.Do(GameCommand.Production(CommandType.OrderFromSpaceport, 0, tank.Index)));
        Assert.Equal(5000 - price, sim.World.Players[0].Credits);
        int[] prices = [.. sim.World.SpaceportPrices];
        sim.RunUntil(() => sim.World.Units.Any(u => u.Def == tank), sim.Data.Rules.Spaceport.DeliveryTicks + 5);
        sim.Run(sim.Data.Rules.Spaceport.PriceChangeTicks);
        Assert.NotEqual(prices, sim.World.SpaceportPrices);
        Assert.False(sim.Do(GameCommand.Production(CommandType.OrderFromSpaceport, 0, sim.Data.Unit("trooper").Index)));
    }

    [Fact]
    public void FoundationCoversWhatItCan()
    {
        Simulation sim = WithBase();
        sim.QueueBuilding(0, "foundation_slab");
        sim.RunUntil(() => sim.QueueOf(0, sim.Data.Building("fabrication_hub")).Ready, 200);
        Assert.True(sim.Place(0, "foundation_slab", 12, 12));
        Assert.Equal(1, sim.World.Foundation[sim.World.CellOf(13, 13)]);
    }

    [Theory]
    [InlineData("data/balance", "fabrication_hub", "foundation_slab", "power_plant")]
    [InlineData("data/ukraine/balance", "command_post", "foundation", "generator_station")]
    public void FoundationsReachFourTilesAndBuildingsKeepTheirDistance(string folder, string hubId, string slabId, string plantId)
    {
        GameData data = GameData.LoadFromDirectory(Path.Combine(TestWorld.GameDirectory, folder));
        MatchSettings settings = TestWorld.Settings();
        var sim = new Simulation(data, TestWorld.FlatMap(), settings);
        sim.Building(0, hubId, 20, 20);
        sim.Run(5);
        BuildingDef slab = sim.Data.Building(slabId), plant = sim.Data.Building(plantId);
        // The hub covers columns 20 to 22, so two slabs side by side fill 23 to 26.
        Assert.True(sim.CanPlace(0, slab, 23, 21));
        Assert.True(sim.CanPlace(0, slab, 25, 21));
        Assert.False(sim.CanPlace(0, slab, 26, 21));
        Assert.True(sim.CanPlace(0, plant, 24, 21));
        Assert.False(sim.CanPlace(0, plant, 25, 21));
    }

    [Fact]
    public void SellingReturnsPartOfThePrice()
    {
        Simulation sim = TestActions.Empty();
        Building barracks = sim.Building(0, "barracks", 10, 10);
        sim.Do(GameCommand.Building(CommandType.SellBuilding, 0, barracks.Id));
        Assert.Equal(5000 + barracks.Def.Cost * sim.Data.Rules.Economy.SellRefundPercent / 100, sim.World.Players[0].Credits);
        Assert.Null(sim.World.FindBuilding(barracks.Id));
        Assert.Equal(0, sim.World.Players[0].Stats.BuildingsLost);
    }

    [Fact]
    public void ThePromisedRefundIsWhatSellingADamagedBuildingGives()
    {
        Simulation sim = TestActions.Empty();
        Building barracks = sim.Building(0, "barracks", 10, 10);
        int undamaged = sim.SellRefund(barracks);
        barracks.Health /= 2;
        int promised = sim.SellRefund(barracks);
        int before = sim.World.Players[0].Credits;
        sim.Do(GameCommand.Building(CommandType.SellBuilding, 0, barracks.Id));
        Assert.InRange(promised, 1, undamaged - 1);
        Assert.Equal(before + promised, sim.World.Players[0].Credits);
    }
}
