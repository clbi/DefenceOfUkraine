using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

public class BeastTests
{
    private static Simulation Desert(Action<char[][]>? paint = null)
    {
        MatchSettings settings = TestWorld.Settings();
        settings.SandBeastEnabled = true;
        return TestActions.Empty(TestWorld.FlatMap(terrain: '.', paint: paint), settings);
    }

    private static void KeepDriving(Simulation sim, Unit unit)
    {
        if (unit is { IsDead: false, Order: UnitOrder.Idle })
        {
            sim.Order(CommandType.Move, unit, unit.Tile(sim).X > 20 ? 14 : 30, 20);
        }
    }

    [Fact]
    public void SwallowsAVehicleAfterAWarning()
    {
        Simulation sim = Desert();
        Unit crawler = sim.Unit(0, "base_crawler", 20, 20);
        int warnedAt = -1;
        for (int i = 0; i < 3000 && !crawler.IsDead; i++)
        {
            // Stop when the ground shakes, which is the wrong thing to do.
            if (warnedAt < 0)
            {
                KeepDriving(sim, crawler);
            }
            sim.Step([]);
            if (warnedAt < 0 && sim.Events.Any(e => e.Type == SimEventType.BeastSurfacing))
            {
                warnedAt = sim.World.Tick;
                sim.Order(CommandType.Stop, crawler);
            }
        }
        Assert.True(crawler.IsDead);
        Assert.InRange(sim.World.Tick - warnedAt, sim.Data.Rules.SandBeast!.WarningTicks - 2, sim.Data.Rules.SandBeast!.WarningTicks + 2);
        Assert.Equal(SandBeastPhase.Digesting, sim.World.Beasts[0].Phase);
    }

    [Fact]
    public void AFastVehicleCanEscape()
    {
        Simulation sim = Desert();
        Unit scout = sim.Unit(0, "scout", 20, 20);
        for (int i = 0; i < 3000 && !sim.Events.Any(e => e.Type == SimEventType.BeastSurfacing); i++)
        {
            KeepDriving(sim, scout);
            if (!sim.Events.Any(e => e.Type == SimEventType.BeastSurfacing))
            {
                sim.Step([]);
            }
        }
        Assert.Equal(SandBeastPhase.Surfacing, sim.World.Beasts[0].Phase);
        sim.Order(CommandType.Move, scout, scout.Tile(sim).X > 24 ? 4 : 44, 40);
        sim.Run(sim.Data.Rules.SandBeast!.WarningTicks + 5);
        Assert.False(scout.IsDead);
    }

    [Fact]
    public void NeverEntersRock()
    {
        Simulation sim = Desert(rows =>
        {
            for (int y = 10; y < 40; y++)
            {
                for (int x = 28; x < 40; x++)
                {
                    rows[y][x] = '#';
                }
            }
        });
        Unit tank = sim.Unit(0, "battle_tank", 34, 20);
        SandBeast beast = sim.World.Beasts[0];
        for (int i = 0; i < 3000; i++)
        {
            if (tank.Order == UnitOrder.Idle)
            {
                sim.Order(CommandType.Move, tank, tank.Tile(sim).Y > 24 ? 34 : 36, tank.Tile(sim).Y > 24 ? 14 : 34);
            }
            sim.Step([]);
            Assert.Equal(Data.Terrain.Sand, sim.World.Terrain[sim.World.CellAtWorld(beast.X, beast.Y)]);
        }
        Assert.False(tank.IsDead);
    }

    [Fact]
    public void CanBeTurnedOff() => Assert.Empty(TestWorld.Create().World.Beasts);
}
