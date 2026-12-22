using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

public class TrenchTests
{
    private const int Ukraine = 0;
    private const int Russia = 1;

    private static readonly GameData Data = GameData.LoadFromDirectory(Path.Combine(TestWorld.GameDirectory, "data/ukraine/balance"));

    private static readonly TrenchRules Rules = Data.Rules.Trenches!;

    private static MatchSettings Settings()
    {
        MatchSettings settings = TestWorld.Settings();
        (settings.Seats[0].Faction, settings.Seats[1].Faction) = (Ukraine, Russia);
        return settings;
    }

    /// <summary>A match with only a command vehicle per player.</summary>
    private static Simulation Arena(char terrain = '#', Action<char[][]>? paint = null)
    {
        var sim = new Simulation(Data, TestWorld.FlatMap(terrain: terrain, paint: paint), Settings());
        sim.World.Units.ForEach(Simulation.Consume);
        sim.World.RemoveDead();
        sim.Movement.Rebuild();
        sim.Unit(0, "command_vehicle", 0, 0);
        sim.Unit(1, "command_vehicle", 47, 0);
        sim.Step([]);
        return sim;
    }

    private static void Trench(Simulation sim, params (int X, int Y)[] tiles)
    {
        foreach ((int x, int y) in tiles)
        {
            sim.World.Trench[sim.World.CellOf(x, y)] = (byte)Rules.DigTicks;
        }
    }

    private static bool Dig(Simulation sim, Unit unit, int x, int y, int toX, int toY)
    {
        // New units only look around every few ticks, and digging needs known ground.
        sim.Run(6);
        GameCommand command = GameCommand.Units(CommandType.Dig, unit.Owner, [unit.Id], x, y);
        command.Amount = sim.World.CellOf(toX, toY);
        return sim.Do(command);
    }

    private static bool IsTrench(Simulation sim, int x, int y) => sim.IsTrench(sim.World.CellOf(x, y));

    [Fact]
    public void AnEngineerDigsTheWholeLineFarFromTheBase()
    {
        Simulation sim = Arena('.');
        Unit engineer = sim.Unit(0, "combat_engineer", 20, 20);
        Assert.True(Dig(sim, engineer, 22, 22, 26, 22));
        sim.RunUntil(() => engineer.Order == UnitOrder.Idle, 5 * Rules.DigTicks + 400);
        for (int x = 22; x <= 26; x++)
        {
            Assert.True(IsTrench(sim, x, 22));
        }
        Assert.Equal(5, sim.World.Trench.Count(ticks => ticks > 0));
    }

    [Fact]
    public void TwoEngineersShareTheWork()
    {
        Simulation sim = Arena();
        Unit first = sim.Unit(0, "combat_engineer", 20, 20), second = sim.Unit(0, "combat_engineer", 21, 20);
        sim.Run(6);
        GameCommand command = GameCommand.Units(CommandType.Dig, 0, [first.Id, second.Id], 20, 21);
        command.Amount = sim.World.CellOf(20, 21);
        Assert.True(sim.Do(command));
        sim.RunUntil(() => IsTrench(sim, 20, 21), Rules.DigTicks / 2 + 5);
    }

    [Fact]
    public void TheTrenchAroundASoldierIsOnlyTheOneTheyStandIn()
    {
        Simulation sim = Arena();
        Trench(sim, (20, 20), (21, 20), (22, 21), (25, 20), (26, 20));
        int[] own = [sim.World.CellOf(20, 20), sim.World.CellOf(21, 20), sim.World.CellOf(22, 21)];
        Assert.Equal(own, sim.TrenchAround(sim.Unit(0, "ua_rifleman", 20, 20)).Order());
        Assert.Empty(sim.TrenchAround(sim.Unit(0, "ua_rifleman", 23, 23)));
        Assert.Empty(sim.TrenchAround(sim.Unit(0, "command_vehicle", 25, 20)));
    }

    [Fact]
    public void OnlyEngineersDigAndOnlyOnOpenGround()
    {
        Simulation sim = Arena(paint: rows => rows[20][25] = '^');
        Unit engineer = sim.Unit(0, "combat_engineer", 20, 20);
        Assert.False(Dig(sim, sim.Unit(0, "ua_rifleman", 21, 21), 22, 22, 24, 22));
        sim.Building(0, "barracks", 22, 18);
        Assert.False(Dig(sim, engineer, 22, 18, 23, 18));
        Assert.False(Dig(sim, engineer, 25, 20, 25, 20));
        Assert.False(Dig(sim, engineer, 45, 45, 46, 45));
        GameCommand outside = GameCommand.Units(CommandType.Dig, 0, [engineer.Id], 20, 21);
        outside.Amount = -1;
        Assert.False(sim.Do(outside));
    }

    [Fact]
    public void SandbreakerHasNoTrenches()
    {
        Simulation sim = TestActions.Empty();
        Unit engineer = sim.Unit(0, "engineer", 20, 20);
        Assert.False(Dig(sim, engineer, 21, 21, 23, 21));
    }

    [Theory]
    [InlineData(0, 0, 4, 2)]
    [InlineData(10, 10, 7, 13)]
    [InlineData(10, 10, 10, 10)]
    [InlineData(10, 10, 40, 40)]
    public void EveryTileOfALineTouchesTheNext(int x, int y, int toX, int toY)
    {
        Simulation sim = Arena();
        IReadOnlyList<int> line = sim.TrenchLine(sim.World.CellOf(x, y), sim.World.CellOf(toX, toY));
        Assert.Equal(Math.Min(Rules.MaxTiles, Math.Abs(toX - x) + Math.Abs(toY - y) + 1), line.Count);
        foreach ((int a, int b) in line.Zip(line.Skip(1)))
        {
            Assert.Equal(1, Math.Abs(sim.World.CellX(a) - sim.World.CellX(b)) + Math.Abs(sim.World.CellY(a) - sim.World.CellY(b)));
        }
    }

    /// <summary>Health that one shot takes from a rifleman.</summary>
    private static int LossFrom(string shooter, int distance, bool inTrench)
    {
        Simulation sim = Arena();
        if (inTrench)
        {
            Trench(sim, (20, 20));
        }
        Unit soldier = sim.Unit(0, "ua_rifleman", 20, 20);
        soldier.Health = soldier.MaxHealth = 100_000;
        Unit enemy = sim.Unit(1, shooter, 20 + distance, 20);
        sim.Run(6);
        sim.Order(CommandType.Attack, enemy, target: soldier.Id);
        sim.RunUntil(() => soldier.Health < soldier.MaxHealth, 400);
        return soldier.MaxHealth - soldier.Health;
    }

    [Fact]
    public void ATrenchStopsBulletsButNotArtilleryOrDrones()
    {
        int open = LossFrom("tigr_m", 3, inTrench: false);
        Assert.InRange(LossFrom("tigr_m", 3, inTrench: true), 1, open * Rules.DamagePercent / 100);
        Assert.Equal(LossFrom("tos1a", 3, inTrench: false), LossFrom("tos1a", 3, inTrench: true));
        Assert.Equal(LossFrom("lancet", 3, inTrench: false), LossFrom("lancet", 3, inTrench: true));
    }

    [Fact]
    public void SoldiersInATrenchShootFurtherAndStayThere()
    {
        Simulation sim = Arena();
        Trench(sim, (20, 20));
        Unit soldier = sim.Unit(0, "ua_rifleman", 20, 20);
        int range = soldier.Def.WeaponDef!.Range;
        Assert.Equal(range * Rules.RangePercent / 100, sim.Trenches.RangeOf(soldier, soldier.Def.WeaponDef));
        Unit tank = sim.Unit(1, "t72b3", 25, 20);
        sim.Run(6);
        sim.Order(CommandType.Attack, tank, target: soldier.Id);
        sim.RunUntil(() => soldier.IsDead || soldier.Health < soldier.MaxHealth, 400);
        sim.Run(40);
        Assert.Equal((20, 20), soldier.Tile(sim));
    }

    [Fact]
    public void AGroupSpreadsAlongTheTrenchItIsSentTo()
    {
        Simulation sim = Arena();
        (int X, int Y)[] trench = [.. Enumerable.Range(20, 5).Select(x => (x, 20))];
        Trench(sim, trench);
        Unit[] soldiers = [.. Enumerable.Range(0, 7).Select(i => sim.Unit(0, "ua_rifleman", 20 + i, 27))];
        Assert.True(sim.Do(GameCommand.Units(CommandType.Move, 0, soldiers.Select(unit => unit.Id), 22, 20)));
        sim.RunUntil(() => soldiers.All(unit => unit.Order == UnitOrder.Idle), 600);
        Assert.All(soldiers, unit => Assert.True(sim.IsInTrench(unit)));
        Assert.Equal(trench.Length, soldiers.Select(unit => unit.Cell).Distinct().Count());
    }

    [Fact]
    public void WhoeverStandsInATrenchHasItsCover()
    {
        Simulation sim = Arena();
        Unit engineer = sim.Unit(0, "combat_engineer", 20, 20);
        Dig(sim, engineer, 21, 20, 21, 20);
        sim.RunUntil(() => IsTrench(sim, 21, 20), 400);
        Unit enemy = sim.Unit(1, "ru_rifleman", 21, 20);
        Assert.True(sim.IsInTrench(enemy));
    }

    [Fact]
    public void TanksCannotCrushSoldiersInATrench()
    {
        Assert.True(Crushed(inTrench: false));
        Assert.False(Crushed(inTrench: true));

        static bool Crushed(bool inTrench)
        {
            // A corridor one tile wide, so that the tank has no way around.
            Simulation sim = Arena(paint: rows =>
            {
                for (int x = 10; x < 30; x++)
                {
                    rows[19][x] = rows[21][x] = '~';
                }
            });
            if (inTrench)
            {
                Trench(sim, (20, 20));
            }
            Unit engineer = sim.Unit(0, "combat_engineer", 20, 20);
            engineer.Health = engineer.MaxHealth = 1_000_000;
            Unit tank = sim.Unit(1, "t72b3", 16, 20);
            sim.Order(CommandType.Move, tank, 28, 20);
            sim.Run(300);
            return engineer.IsDead;
        }
    }

    [Fact]
    public void ABuildingFillsTheTrenchUnderIt()
    {
        Simulation sim = Arena();
        Trench(sim, (20, 20), (24, 20));
        sim.Building(0, "barracks", 20, 20);
        Assert.False(IsTrench(sim, 20, 20));
        Assert.True(IsTrench(sim, 24, 20));
    }

    [Fact]
    public void ASavedMatchContinuesWithItsTrenches()
    {
        Simulation sim = Arena();
        Unit engineer = sim.Unit(0, "combat_engineer", 20, 20);
        Dig(sim, engineer, 22, 20, 25, 20);
        sim.Run(150);
        Simulation loaded = Simulation.Load(Data, sim.Map, sim.Settings, sim.Save());
        Assert.Equal(sim.Checksum(), loaded.Checksum());
        sim.Run(400);
        loaded.Run(400);
        Assert.Equal(sim.Checksum(), loaded.Checksum());
        Assert.True(loaded.IsTrench(loaded.World.CellOf(25, 20)));
    }

    [Fact]
    public void AComputerOpponentDigsInAndMansTheTrench()
    {
        MatchSettings settings = Settings();
        settings.Seats[0].Controller = Controller.AiNormal;
        var sim = new Simulation(Data, TestWorld.FlatMap(64), settings);
        sim.World.Units.ForEach(Simulation.Consume);
        sim.World.RemoveDead();
        sim.Movement.Rebuild();
        sim.Unit(1, "command_vehicle", 57, 57);
        sim.Building(0, "command_post", 10, 10);
        sim.Unit(0, "combat_engineer", 13, 14);
        Unit[] soldiers = [.. Enumerable.Range(0, 6).Select(_ => sim.Unit(0, "ua_rifleman", 14, 14))];
        sim.RunUntil(() => soldiers.All(sim.IsInTrench), 3000);

        // An enemy in front of the trench is met from inside it.
        Unit enemy = sim.Unit(1, "ru_rifleman", sim.World.CellX(soldiers[0].Cell) + 3, sim.World.CellY(soldiers[0].Cell) + 3);
        sim.RunUntil(() => enemy.IsDead, 600);
        Assert.Contains(soldiers, sim.IsInTrench);
    }
}
