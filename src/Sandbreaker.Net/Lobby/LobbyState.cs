using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net;

/// <summary>What the host can put in a seat. A human takes an open seat by joining.</summary>
public enum SeatKind { Open, Closed, AiEasy, AiNormal, AiHard }

/// <summary>Why the match cannot start yet.</summary>
public enum StartProblem
{
    None,
    NeedTwoPlayers,
    /// <summary>Everyone is in the same team.</summary>
    NeedTwoTeams,
    PlayersNotReady,
    /// <summary>A team has more players than the game allows.</summary>
    TeamTooLarge,
}

public sealed record LobbyChat(int Seat, string Name, string Text);

/// <summary>What the lobby knows about a seat besides its <see cref="SeatSettings"/>.</summary>
public sealed class LobbySeat
{
    /// <summary>Empty and free for the next player who joins.</summary>
    public bool Open;
    public bool Ready;
    public bool IsHost;

    /// <summary>Round trip time to the host in milliseconds, or -1 when unknown.</summary>
    public int Ping = -1;

    internal void Sync(StateSync s)
    {
        s.Bool(ref Open);
        s.Bool(ref Ready);
        s.Bool(ref IsHost);
        s.Int(ref Ping);
    }
}

/// <summary>The lobby as every player sees it. Only the host changes it.</summary>
public sealed class LobbyState
{
    /// <summary>Number of player colors and symbols.</summary>
    public const int ColorCount = 4;
    public const int TeamCount = MatchSettings.SeatCount;

    /// <summary>The settings the match will start with. The seed is drawn at the start.</summary>
    public MatchSettings Settings { get; } = new();
    public LobbySeat[] Seats { get; } = [new(), new(), new(), new()];

    /// <summary>Milliseconds until the match starts, or -1 when not everyone is ready.</summary>
    internal int CountdownMilliseconds = -1;

    public bool IsHuman(int seat) => Settings.Seats[seat].Controller == Controller.Human;

    public StartProblem FindStartProblem(TeamRules rules)
    {
        SeatSettings[] active = [.. Settings.Seats.Where(seat => seat.Controller != Controller.Empty)];
        if (active.Length < 2)
        {
            return StartProblem.NeedTwoPlayers;
        }
        if (active.All(seat => seat.Team == active[0].Team))
        {
            return StartProblem.NeedTwoTeams;
        }
        if (Sides.IsAnyTooLarge(Settings, rules))
        {
            return StartProblem.TeamTooLarge;
        }
        return Enumerable.Range(0, Seats.Length).All(seat => !IsHuman(seat) || Seats[seat].Ready)
            ? StartProblem.None
            : StartProblem.PlayersNotReady;
    }

    internal void Sync(StateSync s)
    {
        Settings.Sync(s);
        foreach (LobbySeat seat in Seats)
        {
            seat.Sync(s);
        }
        s.Int(ref CountdownMilliseconds);
    }
}
