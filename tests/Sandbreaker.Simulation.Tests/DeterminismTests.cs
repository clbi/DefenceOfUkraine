using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

public class DeterminismTests
{
    private static Simulation Battle()
    {
        MatchSettings settings = TestWorld.Settings(4, seed: 99);
        settings.SandBeastEnabled = true;
        MapData map = TestWorld.FlatMap(64, paint: rows =>
        {
            for (int y = 16; y < 48; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    rows[y][x] = (x * 7 + y * 3) % 23 == 0 ? '^' : (x + y) % 9 < 2 ? 'c' : y % 11 == 0 ? '~' : '.';
                }
            }
        });
        Simulation sim = TestWorld.Create(map, settings);
        string[] kinds = ["battle_tank", "rocket_truck", "siege_vehicle", "trooper", "rocket_trooper", "scout", "harvester", "skylift",
            "resonance_tank", "turncoat_truck", "colossus_tank", "engineer"];
        for (int seat = 0; seat < 4; seat++)
        {
            int x = seat is 0 or 3 ? 4 : 52, y = seat is 0 or 2 ? 4 : 52;
            sim.Building(seat, "fabrication_hub", x, y);
            sim.Building(seat, "power_plant", x + 3, y);
            sim.Building(seat, "refinery", x + 5, y);
            sim.Building(seat, "heavy_factory", x, y + 3, foundation: false);
            sim.Building(seat, "cannon_turret", x + 4, y + 3);
            for (int i = 0; i < 24; i++)
            {
                sim.Unit(seat, kinds[i % kinds.Length], x + 4, y + 5);
            }
        }
        return sim;
    }

    /// <summary>Random but repeatable orders, legal and illegal ones.</summary>
    private static List<GameCommand> Orders(Simulation sim, DeterministicRandom random)
    {
        var commands = new List<GameCommand>();
        if (random.Next(4) != 0)
        {
            return commands;
        }
        int seat = random.Next(4);
        List<Unit> units = [.. sim.World.Units.Where(u => u.Owner == seat && random.Next(2) == 0)];
        int target = sim.World.Units.Count > 0 ? sim.World.Units[random.Next(sim.World.Units.Count)].Id : 0;
        if (random.Next(3) == 0 && sim.World.Buildings.Count > 0)
        {
            target = sim.World.Buildings[random.Next(sim.World.Buildings.Count)].Id;
        }
        var type = (CommandType)random.Next((int)CommandType.TogglePause);
        if (type is CommandType.SellBuilding or CommandType.Stop && random.Next(20) != 0)
        {
            type = CommandType.AttackMove;
        }
        commands.Add(new GameCommand
        {
            Type = type, Seat = seat, UnitIds = [.. units.Select(u => u.Id)], X = random.Next(66), Y = random.Next(66),
            TargetId = target, TypeIndex = random.Next(18),
        });
        return commands;
    }

    [Fact]
    public void SameSeedAndCommandsGiveTheSameChecksums()
    {
        Simulation a = Battle(), b = Battle();
        var randomA = new DeterministicRandom(5);
        var randomB = new DeterministicRandom(5);
        for (int i = 0; i < 4000; i++)
        {
            a.Step(Orders(a, randomA));
            b.Step(Orders(b, randomB));
            if (i % 20 == 0)
            {
                Assert.Equal(a.Checksum(), b.Checksum());
            }
        }
        Assert.Equal(a.Dump(), b.Dump());
        Assert.Contains(a.World.Players, p => p.Stats.UnitsLost > 5);
    }

    [Fact]
    public void AMatchLoadedInTheMiddleContinuesIdentically()
    {
        Simulation original = Battle();
        Simulation? copy = null;
        var random = new DeterministicRandom(6);
        for (int i = 0; i < 4000; i++)
        {
            if (i % 331 == 0)
            {
                copy = Simulation.Load(original.Data, original.Map, original.Settings, original.Save());
            }
            List<GameCommand> commands = Orders(original, random);
            original.Step(commands);
            copy!.Step(commands);
            if (original.Checksum() != copy.Checksum())
            {
                Assert.Equal(original.Dump(), copy.Dump());
            }
        }
    }

    [Fact]
    public void DifferentSeedsGiveDifferentMatches() =>
        Assert.NotEqual(TestWorld.Create(settings: TestWorld.Settings(seed: 1)).Checksum(),
            TestWorld.Create(settings: TestWorld.Settings(seed: 2)).Checksum());

    [Fact]
    public void CommandsSurviveSerialization()
    {
        var command = new GameCommand { Type = CommandType.Attack, Seat = 2, UnitIds = [4, 9], X = 3, Y = 5, TargetId = 77, TypeIndex = 1, Amount = 8 };
        var writer = new StateWriter();
        command.Sync(writer);
        var copy = new GameCommand();
        copy.Sync(new StateReader(writer.ToArray()));
        var second = new StateWriter();
        copy.Sync(second);
        Assert.Equal(writer.ToArray(), second.ToArray());
    }

    [Fact]
    public void PauseStopsTimeAndIsLimited()
    {
        Simulation sim = TestWorld.Create();
        for (int i = 0; i < 3; i++)
        {
            Assert.True(sim.Do(GameCommand.Simple(CommandType.TogglePause, 0)));
            int tick = sim.World.Tick;
            sim.Run(10);
            Assert.Equal(tick, sim.World.Tick);
            Assert.False(sim.Do(GameCommand.Simple(CommandType.TogglePause, 1)));
            Assert.True(sim.Do(GameCommand.Simple(CommandType.TogglePause, 0)));
        }
        Assert.False(sim.Do(GameCommand.Simple(CommandType.TogglePause, 0)));
    }

    [Fact]
    public void OnlyTheHostHandsOverASeat()
    {
        Simulation sim = TestWorld.Create();
        var command = new GameCommand { Type = CommandType.TakeOver, Seat = 0, TargetId = 1, Amount = (int)Controller.AiNormal };
        Assert.False(sim.Do(command));
        command.Seat = GameCommand.HostSeat;
        Assert.True(sim.Do(command));
        Assert.Equal(Controller.AiNormal, sim.World.Players[1].Controller);
    }
}
