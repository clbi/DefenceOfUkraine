using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;

namespace Sandbreaker.Net;

/// <summary>A match on one computer: the campaign, or a skirmish against computer opponents.</summary>
public sealed class LocalSession(Simulation.Simulation simulation, int localSeat) : IMatchSession
{
    private const int MaxStepsPerUpdate = 5;
    private readonly List<GameCommand> _pending = [];
    private double _accumulator;
    private bool _left;

    public Simulation.Simulation Simulation { get; } = simulation;
    public int LocalSeat { get; } = localSeat;
    public double ReconnectSecondsLeft => 0;
    public float Interpolation { get; private set; }

    public SessionState State => _left ? SessionState.Ended
        : Simulation.World.Finished ? SessionState.Ended
        : Simulation.World.PausedBy >= 0 ? SessionState.Paused
        : SessionState.Running;

    public event Action? Stepped;
    public event Action<ChatMessage>? ChatReceived;
    public event Action<Beacon>? BeaconReceived;

    /// <summary>Every step with the commands that ran in it, for replay recording.</summary>
    public event Action<IReadOnlyList<GameCommand>>? StepExecuted;

    public int PingOf(int seat) => -1;

    public void Submit(GameCommand command)
    {
        command.Seat = LocalSeat;
        _pending.Add(command);
    }

    public void SendChat(string text, bool teamOnly) => ChatReceived?.Invoke(new ChatMessage(LocalSeat, teamOnly, text));
    public void SendBeacon(int x, int y) => BeaconReceived?.Invoke(new Beacon(LocalSeat, x, y));

    public void Update(double deltaSeconds)
    {
        if (_left)
        {
            return;
        }
        double step = 100.0 / (WorldMath.TicksPerSecond * Math.Max(10, Simulation.Settings.GameSpeedPercent));
        _accumulator = Math.Min(_accumulator + deltaSeconds, step * MaxStepsPerUpdate);
        while (_accumulator >= step)
        {
            _accumulator -= step;
            GameCommand[] commands = [.. _pending];
            _pending.Clear();
            Simulation.Step(commands);
            StepExecuted?.Invoke(commands);
            Stepped?.Invoke();
        }
        Interpolation = (float)(_accumulator / step);
    }

    public void Leave() => _left = true;
}
