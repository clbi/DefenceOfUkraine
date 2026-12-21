using Sandbreaker.Simulation.Commands;

namespace Sandbreaker.Net;

/// <summary>Plays a saved match by running its commands through the same simulation again.</summary>
public sealed class ReplaySession : IReplaySession
{
    public const int MaxSpeedPercent = 1600;

    /// <summary>Keeps the picture moving when the computer cannot keep up with a high speed.</summary>
    private const int MaxStepsPerUpdate = 20;

    private readonly MatchRecord _record;
    private readonly ulong _finalChecksum;
    private readonly double _stepSeconds;
    private double _accumulator;
    private int _nextFrame;
    private int _step;
    private int _speedPercent = 100;
    private bool _left;

    internal ReplaySession(Simulation.Simulation simulation, MatchRecord record, ReplayHeader header, ulong finalChecksum)
    {
        Simulation = simulation;
        Header = header;
        _record = record;
        _finalChecksum = finalChecksum;
        _stepSeconds = StepClock.SecondsPerStep(record.Settings);
    }

    public ReplayHeader Header { get; }
    public Simulation.Simulation Simulation { get; }
    public int LocalSeat => -1;
    public int LengthTicks => _record.StepCount;

    /// <summary>Steps played so far, out of <see cref="LengthTicks"/>.</summary>
    public int PositionTicks => _step;
    public bool Paused { get; set; }

    public int SpeedPercent
    {
        get => _speedPercent;
        set => _speedPercent = Math.Clamp(value, 25, MaxSpeedPercent);
    }

    /// <summary>True when the replay has ended in another state than the original match.</summary>
    public bool Diverged { get; private set; }

    public SessionState State => _left || _step >= LengthTicks ? SessionState.Ended
        : Paused ? SessionState.Paused
        : SessionState.Running;

    public double ReconnectSecondsLeft => 0;
    public float Interpolation => State == SessionState.Ended ? 1 : (float)Math.Clamp(_accumulator / _stepSeconds, 0, 1);

    public event Action? Stepped;

    // Chat and beacons are not part of a replay.
    public event Action<ChatMessage>? ChatReceived { add { } remove { } }
    public event Action<Beacon>? BeaconReceived { add { } remove { } }

    public int PingOf(int seat) => -1;
    public void Submit(GameCommand command) { }
    public void SendChat(string text, bool teamOnly) { }
    public void SendBeacon(int x, int y) { }

    public void Update(double deltaSeconds)
    {
        if (State != SessionState.Running)
        {
            return;
        }
        _accumulator = Math.Min(_accumulator + deltaSeconds * SpeedPercent / 100, _stepSeconds * MaxStepsPerUpdate);
        while (_accumulator >= _stepSeconds && State == SessionState.Running)
        {
            _accumulator -= _stepSeconds;
            RunStep();
            // Nobody wants to watch the breaks.
            while (Simulation.World.PausedBy >= 0 && State == SessionState.Running)
            {
                RunStep();
            }
        }
    }

    public void Leave() => _left = true;

    private void RunStep()
    {
        bool hasCommands = _nextFrame < _record.Frames.Count && _record.Frames[_nextFrame].Step == _step;
        Simulation.Step(hasCommands ? _record.Frames[_nextFrame++].Commands : []);
        _step++;
        if (_step == LengthTicks)
        {
            Diverged = Simulation.Checksum() != _finalChecksum;
        }
        Stepped?.Invoke();
    }
}
