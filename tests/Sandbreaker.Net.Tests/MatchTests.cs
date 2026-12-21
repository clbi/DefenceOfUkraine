using System.Text;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net.Tests;

public class MatchTests
{
    private static GameCommand Move(int x, int y) => GameCommand.Units(CommandType.Move, 0, [1, 2, 3], x, y);

    /// <summary>Every player gives an order now and then.</summary>
    private static Action Orders(TestTable table)
    {
        int frame = 0;
        return () =>
        {
            frame++;
            foreach (TestTable.Seat seat in table.Seats.Where((seat, index) => !seat.Frozen && (frame + index * 7) % 31 == 0))
            {
                seat.Session!.Submit(Move(frame % 40, seat.Session.LocalSeat));
            }
        };
    }

    [Theory]
    [InlineData(0.001, 0.0, 0.0)]
    [InlineData(0.150, 0.02, 0.02)]
    [InlineData(0.150, 0.10, 0.10)]
    public void FourComputersStayInSync(double delay, double jitter, double loss)
    {
        TestTable table = TestTable.InMatch(4, table => (table.Network.Delay, table.Network.Jitter, table.Network.Loss) = (delay, jitter, loss));
        table.Run(60, Orders(table));

        table.AssertInSync(atLeastSteps: 1100);
        List<string> expected = TestTable.CommandLog(table.Host, 1000);
        Assert.Equal([0, 1, 2, 3], table.Host.Record.Frames.SelectMany(frame => frame.Commands).Select(command => command.Seat).Distinct().Order());
        Assert.All(table.Seats, seat => Assert.Equal(expected, TestTable.CommandLog(seat.Net, 1000)));
    }

    [Fact]
    public void CommandsRunWithin200MillisecondsOnAGoodConnection()
    {
        TestTable table = TestTable.InMatch(4, table => (table.Network.Delay, table.Network.Jitter) = (0.02, 0.005));
        table.Run(20);
        foreach (TestTable.Seat seat in table.Seats)
        {
            double sent = table.Network.Now;
            double? ran = null;
            seat.Session!.Stepped += () =>
            {
                if (ran is null && seat.Net.Record.Frames.Any(frame => frame.Commands.Any(command => command.X == 33 && command.Seat == seat.Session.LocalSeat)))
                {
                    ran = table.Network.Now;
                }
            };
            seat.Session.Submit(Move(33, 0));
            table.Run(1);
            Assert.InRange(ran!.Value - sent, 0, 0.2);
        }
    }

    [Fact]
    public void AnUnevenConnectionDoesNotStutterForLong()
    {
        TestTable table = TestTable.InMatch(2, table => (table.Network.Delay, table.Network.Jitter) = (0.05, 0.12));
        table.Run(20);
        int stalls = 0;
        float last = 0;
        table.Run(20, () =>
        {
            float now = table.Seats[1].Session!.Interpolation;
            stalls += now == 1 && last == 1 ? 1 : 0;
            last = now;
        });
        Assert.InRange(stalls, 0, 60);
    }

    [Fact]
    public void SpeedSettingChangesThePace()
    {
        TestTable table = TestTable.InMatch(2, table => table.HostLobby.SetSpeed(200));
        int before = table.Host.Record.StepCount;
        table.Run(10);
        Assert.InRange(table.Host.Record.StepCount - before, 395, 405);
        Assert.InRange(table.Seats[1].Net.Record.StepCount, table.Host.Record.StepCount - 5, table.Host.Record.StepCount);
    }

    [Fact]
    public void ReconnectsAfterALostConnection()
    {
        TestTable table = TestTable.InMatch(4);
        table.Run(5, Orders(table));
        table.Network.Cut(table.Seats[2].Transport!);
        table.Network.Reachable = false;
        table.Run(20);

        Assert.All(table.Seats, seat => Assert.Equal(SessionState.WaitingForReconnect, seat.Session!.State));
        Assert.All(table.Seats, seat => Assert.Equal([2], seat.Session!.MissingSeats));
        Assert.InRange(table.Seats[1].Session!.ReconnectSecondsLeft, 40, 56);
        int stopped = table.Host.Record.StepCount;

        table.Network.Reachable = true;
        table.Run(20, Orders(table));
        Assert.All(table.Seats, seat => Assert.Equal(SessionState.Running, seat.Session!.State));
        table.AssertInSync(atLeastSteps: stopped + 100);
    }

    [Fact]
    public void ReturnsAfterACrashWithTheTicket()
    {
        TestTable table = TestTable.InMatch(3);
        table.Run(10, Orders(table));
        TestTable.Seat crashed = table.Seats[1];
        ulong ticket = ((ClientLobby)crashed.Lobby).Ticket;
        table.Network.Cut(crashed.Transport!);
        table.Seats.Remove(crashed);
        table.Run(15);
        Assert.Equal(SessionState.WaitingForReconnect, table.Host.State);

        TestTable.Seat stranger = table.Join("Stranger");
        TestTable.Seat returned = table.Join("Player1", ticket: ticket);
        table.Run(1);
        Assert.Equal(NetError.MatchInProgress, stranger.Error);
        table.Seats.Remove(stranger);
        Assert.Equal(1, returned.Session!.LocalSeat);

        table.Run(10, Orders(table));
        Assert.All(table.Seats, seat => Assert.Equal(SessionState.Running, seat.Session!.State));
        // The replay of the returned player still starts from the beginning.
        int common = returned.Net.Record.StepCount;
        Assert.Equal(TestTable.CommandLog(table.Host, common), TestTable.CommandLog(returned.Net, common));
        Assert.Equal(table.Host.Record.StepCount, common, tolerance: 5);
        List<ulong> host = table.Seats[0].Checksums;
        int offset = host.Count - returned.Checksums.Count - (host.Count - common);
        Assert.Equal(host.Skip(offset).Take(returned.Checksums.Count), returned.Checksums);
    }

    [Fact]
    public void ComputerTakesOverAfterAMinute()
    {
        TestTable table = TestTable.InMatch(3);
        table.Run(3);
        table.Network.Cut(table.Seats[2].Transport!);
        table.Network.Reachable = false;
        table.Run(8 + 58);
        Assert.Equal(SessionState.WaitingForReconnect, table.Host.State);
        table.Run(5);
        Assert.Equal(SessionState.Running, table.Host.State);
        Assert.Equal(SessionState.Running, table.Seats[1].Session!.State);
        Assert.Equal(SessionState.HostLost, table.Seats[2].Session!.State);
        Assert.Equal(NetError.ConnectionLost, table.Seats[2].Session!.CloseReason);

        GameCommand takeOver = Assert.Single(table.Seats[1].Net.Record.Frames).Commands.Single();
        Assert.Equal((CommandType.TakeOver, GameCommand.HostSeat, 2, (int)Controller.AiNormal),
            (takeOver.Type, takeOver.Seat, takeOver.TargetId, takeOver.Amount));
    }

    [Fact]
    public void ComputerTakesOverAtOnceWhenAPlayerLeaves()
    {
        TestTable table = TestTable.InMatch(3);
        table.Seats[2].Session!.Leave();
        table.Seats[2].Frozen = true;
        table.Run(1);
        Assert.Equal(SessionState.Running, table.Host.State);
        Assert.Equal(CommandType.TakeOver, Assert.Single(table.Host.Record.Frames).Commands.Single().Type);
    }

    [Fact]
    public void HostLeavingEndsTheMatch()
    {
        TestTable table = TestTable.InMatch(3);
        table.Run(2);
        table.Host.Leave();
        table.Run(1);
        Assert.Equal(SessionState.Ended, table.Host.State);
        Assert.All(table.Seats.Skip(1), seat =>
        {
            Assert.Equal(SessionState.HostLost, seat.Session!.State);
            Assert.Equal(NetError.HostLeft, seat.Session.CloseReason);
            Assert.NotNull(seat.Session.ReplayPath);
        });
    }

    [Fact]
    public void WaitsForAComputerThatCannotKeepUp()
    {
        TestTable table = TestTable.InMatch(3);
        table.Run(2);
        table.Seats[1].Frozen = true;
        table.Run(5);
        Assert.Equal(SessionState.WaitingForPlayers, table.Host.State);
        Assert.Equal([1], table.Seats[2].Session!.MissingSeats);
        int stopped = table.Host.Record.StepCount;

        table.Seats[1].Frozen = false;
        table.Run(5);
        Assert.All(table.Seats, seat => Assert.Equal(SessionState.Running, seat.Session!.State));
        table.AssertInSync(stopped + 60);
    }

    [Fact]
    public void DifferingStatesStopTheMatchAndSaveComparableLogs()
    {
        TestTable table = TestTable.InMatch(4);
        table.Run(3, Orders(table));
        table.Seats[3].Session!.Simulation.World.Players[1].Cash += 1;
        table.Run(3);

        Assert.All(table.Seats, seat => Assert.Equal(SessionState.Desynced, seat.Session!.State));
        string[] logs = [.. table.Seats.Select(seat => Encoding.UTF8.GetString(seat.Files[seat.Session!.DesyncLogPath!]))];
        Assert.Equal(WithoutSeat(logs[0]), WithoutSeat(logs[1]));
        string[] good = logs[0].Split('\n');
        string[] bad = logs[3].Split('\n');
        Assert.Equal(good.Length, bad.Length);
        Assert.Equal(["seat", "Cash"], good.Zip(bad).Where(pair => pair.First != pair.Second).Select(pair => pair.First.Split('=')[0].Split('.')[^1]));

        static string WithoutSeat(string log) => string.Join('\n', log.Split('\n').Where(line => !line.StartsWith("seat=", StringComparison.Ordinal)));
    }

    [Fact]
    public void ClientsCannotSpeakForOthersOrForTheHost()
    {
        TestTable table = TestTable.InMatch(3);
        void SendRaw(GameCommand command) =>
            table.Seats[1].Transport!.Send(ITransport.HostPeer, new CommandMessage { Command = command }.ToPacket());

        SendRaw(new GameCommand { Type = CommandType.Surrender, Seat = 2 });
        SendRaw(new GameCommand { Type = CommandType.TakeOver, Seat = GameCommand.HostSeat, TargetId = 2 });
        table.Seats[1].Transport!.Send(ITransport.HostPeer, [(byte)MessageType.Command, 1, 2, 3]);
        table.Run(1);
        GameCommand only = Assert.Single(table.Host.Record.Frames).Commands.Single();
        Assert.Equal((CommandType.Surrender, 1), (only.Type, only.Seat));
        Assert.Equal(SessionState.Running, table.Host.State);
    }

    [Fact]
    public void TeamChatAndBeaconsStayInTheTeam()
    {
        TestTable table = TestTable.InMatch(4, table =>
        {
            table.Seats[2].Lobby.SetTeam(1);
            table.Run(0.2);
        });
        var beacons = new List<int>();
        foreach (TestTable.Seat seat in table.Seats)
        {
            seat.Session!.BeaconReceived += _ => beacons.Add(seat.Session.LocalSeat);
        }
        table.Seats[1].Session!.SendChat("secret", teamOnly: true);
        table.Seats[1].Session!.SendChat("hello", teamOnly: false);
        table.Seats[2].Session!.SendBeacon(100, 100);
        table.Run(1);
        Assert.Equal(["1: hello"], table.Seats[0].Chat);
        Assert.Equal(["1: secret", "1: hello"], table.Seats[1].Chat);
        Assert.Equal(["1: secret", "1: hello"], table.Seats[2].Chat);
        Assert.Equal(["1: hello"], table.Seats[3].Chat);
        Assert.Equal([1, 2], beacons.Order());
    }

    [Fact]
    public void StandingStillForAMinuteDoesNotLoseTheOthers()
    {
        TestTable table = TestTable.InMatch(3);
        table.Run(2);
        table.Network.Cut(table.Seats[1].Transport!);
        table.Network.Reachable = false;
        table.Run(50);
        Assert.Equal([1], table.Host.MissingSeats);
    }
}
