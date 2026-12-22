using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net.Tests;

public class LobbyTests
{
    [Fact]
    public void EveryoneSeesTheSameLobby()
    {
        TestTable table = TestTable.WithPlayers(4);
        table.Seats[2].Lobby.SetName("  Zoe\n ");
        table.Seats[2].Lobby.SetFaction(2);
        table.HostLobby.SetCredits(10000);
        table.Run(0.5);

        Assert.Equal([0, 1, 2, 3], table.Seats.Select(seat => seat.Lobby.LocalSeat));
        Assert.All(table.Seats, seat =>
        {
            Assert.Equal(table.HostLobby.State.Settings.ToBytes(), seat.Lobby.State.Settings.ToBytes());
            Assert.Equal("Zoe", seat.Lobby.State.Settings.Seats[2].Name);
            Assert.Equal(2, seat.Lobby.State.Settings.Seats[2].Faction);
            Assert.Equal(10000, seat.Lobby.State.Settings.StartingCredits);
        });
    }

    [Fact]
    public void FifthPlayerIsRefused()
    {
        TestTable table = TestTable.WithPlayers(5);
        Assert.Equal(NetError.LobbyFull, table.Seats[4].Error);
    }

    [Theory]
    [InlineData("version", NetError.VersionMismatch)]
    [InlineData("map", NetError.MapMismatch)]
    public void PlayersWithOtherFilesAreRefused(string difference, NetError expected)
    {
        TestTable table = TestTable.WithPlayers(1);
        GameContext context = difference == "version"
            ? TestTable.Context(version: "2.0")
            : TestTable.Context(maps: [TestTable.FlatMap("big", 4, ground: '.'), TestTable.SmallMap]);
        TestTable.Seat seat = table.Join("Late", context);
        table.Run(0.5);
        Assert.Equal(expected, seat.Error);
        Assert.True(table.HostLobby.State.Seats[1].Open);
    }

    [Fact]
    public void NoAnswerFromTheHostIsReported()
    {
        TestTable table = TestTable.WithPlayers(1);
        table.Network.Reachable = false;
        TestTable.Seat seat = table.Join("Lost");
        table.Run(11);
        Assert.Equal(NetError.ConnectionFailed, seat.Error);
    }

    [Fact]
    public void ColorsAndStartPositionsSwap()
    {
        TestTable table = TestTable.WithPlayers(4);
        table.Seats[1].Lobby.SetColor(3);
        table.Seats[1].Lobby.SetStartPosition(0);
        table.Run(0.2);
        SeatSettings[] seats = table.HostLobby.State.Settings.Seats;
        Assert.Equal([0, 3, 2, 1], seats.Select(seat => seat.Color));
        Assert.Equal([1, 0, 2, 3], seats.Select(seat => seat.StartPosition));
    }

    [Fact]
    public void ValuesOutOfRangeAreIgnored()
    {
        TestTable table = TestTable.WithPlayers(2);
        byte[] before = table.HostLobby.State.Settings.ToBytes();
        Lobby guest = table.Seats[1].Lobby;
        guest.SetColor(-1);
        guest.SetTeam(99);
        guest.SetFaction(3);
        guest.SetStartPosition(4);
        table.HostLobby.SetCredits(123);
        table.Run(0.2);
        Assert.Equal(before, table.HostLobby.State.Settings.ToBytes());
    }

    [Fact]
    public void SmallMapRemovesComputersButNotHumans()
    {
        TestTable table = TestTable.WithPlayers(2);
        table.HostLobby.SetSeat(2, SeatKind.AiHard);
        table.HostLobby.SetSeat(3, SeatKind.AiEasy);
        Assert.True(table.HostLobby.SetMap("small"));
        LobbyState state = table.HostLobby.State;
        Assert.Equal([Controller.Human, Controller.Human, Controller.Empty, Controller.Empty], state.Settings.Seats.Select(seat => seat.Controller));
        Assert.False(table.HostLobby.SetSeat(2, SeatKind.AiEasy));
        Assert.DoesNotContain(state.Seats, seat => seat.Open);

        Assert.True(table.HostLobby.SetMap("big"));
        Assert.Equal(2, state.Seats.Count(seat => seat.Open));
        table.Join("Third");
        table.Run(0.3);
        Assert.False(table.HostLobby.SetMap("small"));
        Assert.Equal("big", state.Settings.MapId);
    }

    [Fact]
    public void PlayerOnASmallMapGetsAValidStart()
    {
        TestTable table = TestTable.WithPlayers(2);
        table.Seats[1].Lobby.SetStartPosition(3);
        table.Run(0.2);
        table.HostLobby.SetMap("small");
        Assert.Equal([0, 1], table.HostLobby.State.Settings.Seats.Take(2).Select(seat => seat.StartPosition).Order());
        Assert.Equal(4, table.HostLobby.State.Settings.Seats.Select(seat => seat.StartPosition).Distinct().Count());
    }

    [Fact]
    public void MapThatAGuestLacksCannotBeChosen()
    {
        TestTable table = TestTable.WithPlayers(1);
        table.Join("Guest", TestTable.Context(maps: [TestTable.BigMap]));
        table.Run(0.3);
        Assert.False(table.HostLobby.SetMap("small"));
    }

    [Fact]
    public void StartsWhenEveryoneIsReady()
    {
        TestTable table = TestTable.WithPlayers(3);
        table.Seats[0].Lobby.SetReady(true);
        table.Seats[1].Lobby.SetReady(true);
        table.Run(5);
        Assert.Equal(StartProblem.PlayersNotReady, table.Seats[1].Lobby.StartProblem);
        Assert.Null(table.Seats[2].Session);

        table.Seats[2].Lobby.SetReady(true);
        table.Run(1);
        Assert.InRange(table.Seats[2].Lobby.CountdownSeconds!.Value, 1.8, 2.2);
        table.Run(3);
        Assert.All(table.Seats, seat => Assert.Equal(SessionState.Running, seat.Session!.State));
    }

    [Fact]
    public void AnyChangeStopsTheCountdown()
    {
        TestTable table = TestTable.WithPlayers(2);
        table.Seats[0].Lobby.SetReady(true);
        table.Seats[1].Lobby.SetReady(true);
        table.Run(1);
        table.HostLobby.SetSandBeast(false);
        table.Run(5);
        Assert.All(table.Seats, seat => Assert.Null(seat.Session));
        Assert.Null(table.Seats[1].Lobby.CountdownSeconds);
    }

    [Fact]
    public void NeedsOpponents()
    {
        TestTable table = TestTable.WithPlayers(1);
        Assert.Equal(StartProblem.NeedTwoPlayers, table.HostLobby.StartProblem);
        table.HostLobby.SetSeat(1, SeatKind.AiNormal);
        table.HostLobby.SetAiTeam(1, 0);
        Assert.Equal(StartProblem.NeedTwoTeams, table.HostLobby.StartProblem);
        table.HostLobby.SetAiTeam(1, 1);
        Assert.Equal(StartProblem.PlayersNotReady, table.HostLobby.StartProblem);
    }

    [Fact]
    public void KickedAndLeavingPlayersFreeTheirSeats()
    {
        TestTable table = TestTable.WithPlayers(4);
        table.HostLobby.Kick(1);
        table.Seats[2].Lobby.Leave();
        table.Network.Host.Poll();
        table.Run(0.3);
        Assert.Equal(NetError.Kicked, table.Seats[1].Error);
        Assert.Equal([false, true, true, false], table.Seats[3].Lobby.State.Seats.Select(seat => seat.Open));
    }

    [Fact]
    public void HostLeavingClosesTheLobby()
    {
        TestTable table = TestTable.WithPlayers(2);
        table.HostLobby.Leave();
        table.Run(0.3);
        Assert.Equal(NetError.HostLeft, table.Seats[1].Error);
        Assert.True(table.Network.Host.IsDisposed);
    }

    [Fact]
    public void ChatReachesEveryoneWithTheRightSender()
    {
        TestTable table = TestTable.WithPlayers(3);
        table.Seats[1].Lobby.SendChat("Hello\u0007 there");
        table.Seats[0].Lobby.SendChat("   ");
        table.Run(0.3);
        Assert.All(table.Seats, seat => Assert.Equal(["Player1: Hello there"], seat.Chat));
    }

    [Fact]
    public void GarbageGetsAPlayerRemoved()
    {
        TestTable table = TestTable.WithPlayers(3);
        for (int i = 0; i < 20; i++)
        {
            table.Seats[1].Transport!.Send(ITransport.HostPeer, [(byte)(i * 13), 255, 255, 255, 127]);
        }
        table.Run(0.5);
        Assert.Equal(NetError.ProtocolError, table.Seats[1].Error);
        Assert.True(table.HostLobby.State.IsHuman(2));
    }

    [Fact]
    public void FactionsAreSidesWhereTheGameSaysSo()
    {
        TestTable table = TestTable.WithPlayers(3, ukraine: true);
        table.HostLobby.SetSeat(3, SeatKind.AiEasy);
        table.Run(0.2);
        SeatSettings[] seats = table.Seats[1].Lobby.State.Settings.Seats;
        Assert.Equal([0, 1, 0, 1], seats.Select(seat => seat.Faction));
        Assert.Equal([0, 1, 0, 1], seats.Select(seat => seat.Team));
        Assert.All(seats, seat => Assert.Equal(seat.Team, seat.StartPosition / 2));

        // Two friends want to play together against the computer: first one side is too large.
        table.Seats[1].Lobby.SetFaction(0);
        table.Seats[1].Lobby.SetTeam(1);
        table.Run(0.2);
        Assert.Equal(StartProblem.TeamTooLarge, table.Seats[1].Lobby.StartProblem);
        table.Seats[2].Lobby.SetFaction(1);
        table.Run(0.2);
        Assert.Equal(StartProblem.PlayersNotReady, table.Seats[1].Lobby.StartProblem);
        Assert.Equal([0, 0, 1, 1], table.Seats[1].Lobby.State.Settings.Seats.Select(seat => seat.Team));
    }

    [Fact]
    public void PlayersOfTheOtherGameAreRefused()
    {
        TestTable table = TestTable.WithPlayers(1);
        TestTable.Seat seat = table.Join("Guest", TestTable.UkraineContext());
        table.Run(0.5);
        Assert.Equal(NetError.OtherGame, seat.Error);
    }
}
