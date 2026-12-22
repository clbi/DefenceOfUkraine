using System.Diagnostics;
using Sandbreaker.Simulation.Ai;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net.Tests;

/// <summary>Whole matches with bases, harvesting and fighting, over a bad connection.</summary>
public class RealMatchTests(Xunit.Abstractions.ITestOutputHelper output)
{
    /// <summary>
    /// Plays a human seat the way the computer opponent would, but from outside the simulation:
    /// its commands travel over the network like those of a person.
    /// </summary>
    private sealed class Bot(IMatchSession session)
    {
        private readonly AiMemory _memory = new();
        private readonly List<GameCommand> _commands = [];

        public void Attach() => session.Stepped += () =>
        {
            if (!session.Simulation.World.Players[session.LocalSeat].IsAlive || session.Simulation.World.PausedBy >= 0)
            {
                return;
            }
            AiController.Think(session.Simulation.View(session.LocalSeat), _memory, _commands);
            _commands.ForEach(session.Submit);
            _commands.Clear();
        };
    }

    [Fact]
    public void FourPlayersFightOverABadConnection()
    {
        MapData map = TestTable.RealMap("pinwheel-dunes");
        var table = new TestTable { ChecksumInterval = 20 };
        (table.Network.Delay, table.Network.Jitter, table.Network.Loss) = (0.150, 0.02, 0.02);
        table.AddHost(map);
        for (int i = 1; i < 4; i++)
        {
            table.Join($"Player{i}", maps: [map, TestTable.SmallMap]);
            table.Run(2);
        }
        table.HostLobby.SetSpeed(200);
        table.StartMatch();
        table.Seats.ForEach(seat => new Bot(seat.Session!).Attach());
        var clock = Stopwatch.StartNew();

        // A pause, a broken connection that comes back, and a player who leaves in the middle.
        table.Run(60);
        table.Seats[1].Session!.Submit(GameCommand.Simple(CommandType.TogglePause, 1));
        table.Run(3);
        Assert.All(table.Seats, seat => Assert.Equal(SessionState.Paused, seat.Session!.State));
        table.Seats[1].Session!.Submit(GameCommand.Simple(CommandType.TogglePause, 1));
        table.Run(30);
        table.Network.Cut(table.Seats[2].Transport!);
        table.Run(40);
        Assert.All(table.Seats, seat => Assert.Equal(SessionState.Running, seat.Session!.State));
        TestTable.Seat leaver = table.Seats[3];
        leaver.Session!.Leave();
        table.Seats.Remove(leaver);
        table.Run(150);

        World world = table.Host.Simulation.World;
        output.WriteLine($"{world.Tick} ticks, {world.Units.Count} units, {world.Buildings.Count} buildings, {clock.Elapsed.TotalSeconds:0} s");
        Assert.True(world.Players[3].IsAi || world.Players[3].Eliminated);
        Assert.True(world.Players.Sum(player => player.Stats.UnitsLost) > 0, "Nobody fought.");
        table.AssertInSync(atLeastSteps: 450);

        foreach (TestTable.Seat seat in table.Seats)
        {
            seat.Session!.Leave();
        }
        GameContext context = TestTable.Context(maps: [map]);
        ReplaySession replay = ReplayFile.Open(context, new MemoryStream(table.Seats[2].Files[table.Seats[2].Session!.ReplayPath!]));
        replay.SpeedPercent = ReplaySession.MaxSpeedPercent;
        while (replay.State == SessionState.Running)
        {
            replay.Update(1);
        }
        Assert.False(replay.Diverged);
    }

    [Fact]
    public void CrashedPlayerReturnsToABattle()
    {
        MapData map = TestTable.RealMap("twin-ledges");
        var table = new TestTable { ChecksumInterval = 20 };
        table.AddHost(map);
        table.Join("Player1", maps: [map, TestTable.SmallMap]);
        table.Run(1);
        table.HostLobby.SetSpeed(200);
        table.StartMatch();
        table.Seats.ForEach(seat => new Bot(seat.Session!).Attach());
        table.Run(120);

        TestTable.Seat crashed = table.Seats[1];
        table.Network.Cut(crashed.Transport!);
        table.Seats.Remove(crashed);
        table.Run(10);
        TestTable.Seat returned = table.Join("Player1", ticket: ((ClientLobby)crashed.Lobby).Ticket, maps: [map, TestTable.SmallMap]);
        table.Run(1);
        new Bot(returned.Session!).Attach();
        table.Run(120);

        // The checksums that the computers exchange themselves have found no difference.
        Assert.All(table.Seats, seat => Assert.Equal(SessionState.Running, seat.Session!.State));
        Assert.True(returned.Checksums.Count > 200);
        Assert.InRange(table.Host.Record.StepCount - returned.Net.Record.StepCount, 0, 5);
    }

    [Fact]
    public void TwoFriendsDefendUkraineUntilReinforcementsCome()
    {
        MapData map = TestTable.RealMap("pinwheel-dunes");
        var files = new Dictionary<string, byte[]>();
        var table = new TestTable { ChecksumInterval = 20 };
        (table.Network.Delay, table.Network.Jitter, table.Network.Loss) = (0.080, 0.02, 0.02);
        table.AddHost(map, TestTable.UkraineContext(maps: map));
        table.Join("Friend", TestTable.UkraineContext(files, map));
        table.Run(2);
        table.Seats[1].Lobby.SetFaction(0);
        foreach (int seat in new[] { 2, 3 })
        {
            table.HostLobby.SetSeat(seat, SeatKind.AiEasy);
            table.HostLobby.SetAiFaction(seat, 1);
        }
        table.HostLobby.SetSpeed(200);
        table.StartMatch();
        table.Seats.ForEach(seat => new Bot(seat.Session!).Attach());

        World world = table.Host.Simulation.World;
        Assert.Equal([0, 0, 1, 1], world.Players.Select(player => player.Team));
        int[] arrivals = new int[4];
        table.Host.Stepped += () =>
        {
            foreach (SimEvent happened in table.Host.Simulation.Events.Where(happened => happened.Type == SimEventType.ReinforcementsArrived))
            {
                arrivals[happened.Seat]++;
            }
        };
        for (int i = 0; i < 40 && arrivals[..2].Contains(0); i++)
        {
            table.Run(10);
        }
        table.Run(10);
        Assert.All(arrivals[..2], count => Assert.True(count > 0));
        Assert.Equal([0, 0], arrivals[2..]);
        table.AssertInSync(atLeastSteps: 250);

        table.Seats[1].Session!.Leave();
        ReplaySession replay = ReplayFile.Open(TestTable.UkraineContext(maps: map), new MemoryStream(files[table.Seats[1].Session!.ReplayPath!]));
        replay.SpeedPercent = ReplaySession.MaxSpeedPercent;
        while (replay.State == SessionState.Running)
        {
            replay.Update(1);
        }
        Assert.False(replay.Diverged);
    }
}
