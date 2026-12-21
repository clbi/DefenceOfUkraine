using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net.Tests;

public class ReplayTests
{
    private static (GameContext Context, byte[] File, List<ulong> Checksums) RecordMatch(int steps = 300)
    {
        var files = new Dictionary<string, byte[]>();
        GameContext context = TestTable.Context(files);
        var settings = new MatchSettings { Seed = 7, MapId = "big", StartingCredits = 5000 };
        for (int seat = 0; seat < 2; seat++)
        {
            settings.Seats[seat] = new SeatSettings
            {
                Controller = seat == 0 ? Controller.Human : Controller.AiNormal, Name = $"P{seat}", Team = seat, StartPosition = seat, Color = seat,
            };
        }
        var session = new LocalSession(new Simulation.Simulation(TestTable.Data, TestTable.BigMap, settings), 0, context);
        var checksums = new List<ulong>();
        session.Stepped += () => checksums.Add(session.Simulation.Checksum());
        for (int i = 0; i < steps; i++)
        {
            if (i % 40 == 5)
            {
                session.Submit(GameCommand.Units(CommandType.Move, 0, session.Simulation.World.Units.Where(unit => unit.Owner == 0).Select(unit => unit.Id), i % 30, 20));
            }
            session.Update(0.05);
        }
        session.Leave();
        return (context, files[session.ReplayPath!], checksums);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(800)]
    public void ReplayGoesThroughTheSameStates(int speed)
    {
        var (context, file, expected) = RecordMatch();
        ReplaySession replay = ReplayFile.Open(context, new MemoryStream(file));
        var checksums = new List<ulong>();
        replay.Stepped += () => checksums.Add(replay.Simulation.Checksum());
        replay.SpeedPercent = speed;
        double time = 0;
        while (replay.State == SessionState.Running)
        {
            replay.Update(1.0 / 60);
            time += 1.0 / 60;
        }
        Assert.Equal(expected, checksums);
        Assert.False(replay.Diverged);
        Assert.Equal(expected.Count * 0.05 * 100 / speed, time, tolerance: 0.1);
    }

    [Fact]
    public void HeaderTellsWhatTheReplayContains()
    {
        var (context, file, expected) = RecordMatch();
        ReplayHeader header = ReplayFile.ReadHeader(context, new MemoryStream(file));
        Assert.Equal((expected.Count, "big", "P1", true), (header.LengthTicks, header.Settings.MapId, header.Settings.Seats[1].Name, header.Playable));

        GameContext other = TestTable.Context(version: "2.0");
        Assert.False(ReplayFile.ReadHeader(other, new MemoryStream(file)).Playable);
        Assert.Throws<InvalidDataException>(() => ReplayFile.Open(other, new MemoryStream(file)));
    }

    [Fact]
    public void DamagedFilesAreRefused()
    {
        var (context, file, _) = RecordMatch(100);
        Assert.Throws<InvalidDataException>(() => ReplayFile.ReadHeader(context, new MemoryStream([1, 2, 3])));
        Assert.Throws<InvalidDataException>(() => ReplayFile.ReadHeader(context, new MemoryStream(new byte[5000])));
        Assert.Throws<InvalidDataException>(() => ReplayFile.Open(context, new MemoryStream(file[..^10])));
    }

    [Fact]
    public void AllPlayersOfANetworkMatchSaveTheSameMatch()
    {
        TestTable table = TestTable.InMatch(2);
        table.Seats[1].Session!.Submit(GameCommand.Units(CommandType.Move, 0, [1], 5, 5));
        table.Run(5);
        foreach (TestTable.Seat seat in table.Seats)
        {
            seat.Session!.Leave();
            ReplaySession replay = ReplayFile.Open(TestTable.Context(), new MemoryStream(seat.Files[seat.Session.ReplayPath!]));
            replay.SpeedPercent = 1600;
            for (int i = 0; i < 2000; i++)
            {
                replay.Update(0.05);
            }
            Assert.Equal(SessionState.Ended, replay.State);
            Assert.False(replay.Diverged);
            Assert.Equal(seat.Checksums[^1], replay.Simulation.Checksum());
        }
    }
}
