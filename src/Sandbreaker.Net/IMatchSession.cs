using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net;

public enum SessionState
{
    Running,
    /// <summary>A player paused the match.</summary>
    Paused,
    /// <summary>Waiting for late commands from another computer.</summary>
    WaitingForPlayers,
    /// <summary>A player lost the connection and may come back.</summary>
    WaitingForReconnect,
    /// <summary>Checksums differ. The match is stopped and a log has been saved.</summary>
    Desynced,
    HostLost,
    Ended,
}

public sealed record ChatMessage(int Seat, bool TeamOnly, string Text);

/// <summary>A marker that a player shows to the team. X and Y are world units.</summary>
public sealed record Beacon(int Seat, int X, int Y);

/// <summary>
/// A running match as the match screen sees it. Local games, network games and replays all
/// implement this, so the screen does not care which one it shows.
/// </summary>
public interface IMatchSession
{
    Simulation.Simulation Simulation { get; }

    /// <summary>Seat controlled on this computer, or -1 for a spectator or a replay.</summary>
    int LocalSeat { get; }
    SessionState State { get; }

    /// <summary>Seconds left to reconnect when <see cref="State"/> is WaitingForReconnect.</summary>
    double ReconnectSecondsLeft { get; }

    /// <summary>How far the drawing is between the last two steps, 0..1.</summary>
    float Interpolation { get; }

    /// <summary>Round trip time to a seat in milliseconds, or -1 when unknown.</summary>
    int PingOf(int seat);

    /// <summary>Saved replay and desync log relative to user://, or null until saved.</summary>
    string? ReplayPath => null;
    string? DesyncLogPath => null;

    /// <summary>Seats the match is waiting for.</summary>
    IReadOnlyList<int> MissingSeats => [];

    /// <summary>Raised after every step, while <c>Simulation.Events</c> holds what happened in it.</summary>
    event Action? Stepped;
    event Action<ChatMessage>? ChatReceived;
    event Action<Beacon>? BeaconReceived;

    /// <summary>Queues a command from the local player. It runs a few steps later.</summary>
    void Submit(GameCommand command);
    void SendChat(string text, bool teamOnly);
    void SendBeacon(int x, int y);

    /// <summary>Call every frame with the time since the last call.</summary>
    void Update(double deltaSeconds);
    void Leave();
}

public interface IReplaySession : IMatchSession
{
    int SpeedPercent { get; set; }
    bool Paused { get; set; }
    int LengthTicks { get; }
}
