using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

public class MovementTests
{
    /// <summary>A mountain wall down the middle with a gap at the bottom.</summary>
    private static MapData WallMap(int gapRow = 44) => TestWorld.FlatMap(paint: rows =>
    {
        for (int y = 0; y < rows.Length; y++)
        {
            if (y != gapRow)
            {
                rows[y][24] = '^';
            }
        }
    });

    [Fact]
    public void UnitReachesItsGoal()
    {
        Simulation sim = TestActions.Empty();
        Unit tank = sim.Unit(0, "battle_tank", 10, 10);
        Assert.True(sim.Order(CommandType.Move, tank, 30, 22));
        sim.RunUntil(() => tank.Order == UnitOrder.Idle, 600);
        Assert.Equal((30, 22), tank.Tile(sim));
    }

    [Fact]
    public void VehicleDrivesAroundMountainsButInfantryCrosses()
    {
        Simulation sim = TestActions.Empty(WallMap());
        Unit scout = sim.Unit(0, "scout", 20, 10);
        Unit trooper = sim.Unit(0, "trooper", 20, 14);
        sim.Order(CommandType.Move, scout, 28, 10);
        sim.Order(CommandType.Move, trooper, 28, 14);
        bool vehicleOnMountain = false, infantryOnMountain = false, trooperArrived = false;
        for (int i = 0; i < 900; i++)
        {
            sim.Step([]);
            vehicleOnMountain |= sim.World.Terrain[scout.Cell] == Terrain.Mountain;
            // It may step aside for the scout later, so only the arrival counts.
            trooperArrived |= trooper.Tile(sim) == (28, 14);
            infantryOnMountain |= sim.World.Terrain[trooper.Cell] == Terrain.Mountain;
        }
        Assert.False(vehicleOnMountain);
        Assert.True(infantryOnMountain);
        Assert.Equal((28, 10), scout.Tile(sim));
        Assert.True(trooperArrived);
    }

    [Theory]
    [InlineData('w', false, false)]
    [InlineData('=', true, true)]
    [InlineData('f', true, false)]
    [InlineData('t', true, false)]
    public void TerrainDecidesWhoCanEnter(char symbol, bool infantry, bool vehicles)
    {
        Simulation sim = TestActions.Empty(TestWorld.FlatMap(paint: rows => rows[20][20] = symbol));
        Assert.Equal(infantry, sim.CanEnter(sim.Unit(0, "trooper", 10, 10).Def, 20, 20));
        Assert.Equal(vehicles, sim.CanEnter(sim.Unit(0, "battle_tank", 12, 10).Def, 20, 20));
    }

    [Fact]
    public void VehicleCrossesWaterOnTheBridge()
    {
        MapData map = TestWorld.FlatMap(paint: rows =>
        {
            for (int y = 0; y < rows.Length; y++)
            {
                Array.Fill(rows[y], y is >= 30 and < 35 ? '=' : 'w', 22, 6);
            }
        });
        Simulation sim = TestActions.Empty(map);
        Unit tank = sim.Unit(0, "battle_tank", 18, 24);
        sim.Order(CommandType.Move, tank, 32, 24);
        bool crossed = false;
        for (int i = 0; i < 900 && tank.Order != UnitOrder.Idle; i++)
        {
            sim.Step([]);
            Assert.NotEqual(Terrain.Water, sim.World.Terrain[tank.Cell]);
            crossed |= sim.World.Terrain[tank.Cell] == Terrain.Bridge;
        }
        Assert.True(crossed);
        Assert.Equal((32, 24), tank.Tile(sim));
    }

    [Fact]
    public void UnreachableGoalEndsAtTheClosestPlace()
    {
        Simulation sim = TestActions.Empty(WallMap(gapRow: -1));
        Unit tank = sim.Unit(0, "battle_tank", 10, 10);
        sim.Order(CommandType.Move, tank, 40, 10);
        sim.RunUntil(() => tank.Order == UnitOrder.Idle, 900);
        Assert.Equal((23, 10), tank.Tile(sim));
    }

    [Fact]
    public void DunesSlowVehiclesDown()
    {
        Simulation rock = TestActions.Empty(), dunes = TestActions.Empty(TestWorld.FlatMap(terrain: '~'));
        int[] ticks = new int[2];
        foreach ((Simulation sim, int i) in new[] { (rock, 0), (dunes, 1) })
        {
            Unit tank = sim.Unit(0, "battle_tank", 10, 10);
            sim.Order(CommandType.Move, tank, 30, 10);
            ticks[i] = sim.RunUntil(() => tank.Order == UnitOrder.Idle, 2000);
        }
        Assert.InRange(ticks[1], ticks[0] * 3 / 2, ticks[0] * 2);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(40)]
    public void GroupArrivesWithoutOverlapping(int count)
    {
        Simulation sim = TestActions.Empty(WallMap(gapRow: 24));
        List<Unit> tanks = [.. Enumerable.Range(0, count).Select(i => sim.Unit(0, "battle_tank", 6 + i % 8, 20 + i / 8))];
        sim.Do(GameCommand.Units(CommandType.Move, 0, tanks.Select(t => t.Id), 38, 24));
        for (int i = 0; i < 3000 && tanks.Any(t => t.Order != UnitOrder.Idle); i++)
        {
            sim.Step([]);
            Assert.Equal(count, tanks.Select(t => t.Cell).Distinct().Count());
        }
        Assert.All(tanks, tank => Assert.Equal(UnitOrder.Idle, tank.Order));
        int radius = count > 10 ? 6 : 3;
        Assert.All(tanks, tank =>
        {
            Assert.InRange(tank.Tile(sim).X, 38 - radius, 38 + radius);
            Assert.InRange(tank.Tile(sim).Y, 24 - radius, 24 + radius);
        });
    }

    [Fact]
    public void TwoTanksPassEachOther()
    {
        Simulation sim = TestActions.Empty();
        Unit a = sim.Unit(0, "battle_tank", 10, 20), b = sim.Unit(0, "battle_tank", 30, 20);
        sim.Order(CommandType.Move, a, 30, 20);
        sim.Order(CommandType.Move, b, 10, 20);
        sim.RunUntil(() => a.Order == UnitOrder.Idle && b.Order == UnitOrder.Idle, 900);
        Assert.Equal((30, 20), a.Tile(sim));
        Assert.Equal((10, 20), b.Tile(sim));
    }

    [Fact]
    public void TankCrushesEnemyInfantryButNotItsOwn()
    {
        Simulation sim = TestActions.Empty();
        Unit tank = sim.Unit(0, "harvester", 10, 20);
        Unit enemy = sim.Unit(1, "engineer", 14, 20);
        Unit own = sim.Unit(0, "engineer", 18, 20);
        sim.Order(CommandType.Move, tank, 24, 20);
        sim.Run(600);
        Assert.True(enemy.IsDead);
        Assert.False(own.IsDead);
        Assert.Equal((24, 20), tank.Tile(sim));
    }

    [Fact]
    public void StopHaltsAtTheNextTile()
    {
        Simulation sim = TestActions.Empty();
        Unit tank = sim.Unit(0, "battle_tank", 10, 20);
        sim.Order(CommandType.Move, tank, 40, 20);
        sim.Run(60);
        sim.Order(CommandType.Stop, tank);
        sim.Run(20);
        int cell = tank.Cell;
        sim.Run(100);
        Assert.Equal(cell, tank.Cell);
        Assert.Equal(-1, tank.NextCell);
    }

    [Fact]
    public void NobodyCanMoveUnitsOfOthers()
    {
        Simulation sim = TestActions.Empty();
        Unit tank = sim.Unit(1, "battle_tank", 10, 20);
        Assert.False(sim.Do(GameCommand.Units(CommandType.Move, 0, [tank.Id], 30, 20)));
        Assert.Equal(UnitOrder.Idle, tank.Order);
    }
}
