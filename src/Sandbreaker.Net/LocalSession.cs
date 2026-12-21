using Sandbreaker.Simulation.Commands;

namespace Sandbreaker.Net;

/// <summary>A match on one computer: the campaign, or a skirmish against computer opponents.</summary>
public sealed class LocalSession : IMatchSession
{
    private const int MaxStepsPerUpdate = 5;
    private readonly GameContext? _context;
    private readonly MatchRecord? _record;
    private readonly double _stepSeconds;
    private List<GameCommand> _pending = [];
    private double _accumulator;
    private bool _left;

    /// <param name="context">Needed to save a replay. Leave it out for a match that should not have one.</param>
    public LocalSession(Simulation.Simulation simulation, int localSeat, GameContext? context = null)
    {
        Simulation = simulation;
        LocalSeat = localSeat;
        _stepSeconds = StepClock.SecondsPerStep(simulation.Settings);
        if (context is not null && simulation.World.Tick == 0)
        {
            _context = context;
            _record = new MatchRecord(simulation.Settings);
        }
    }

    public Simulation.Simulation Simulation { get; }
    public int LocalSeat { get; }
    public double ReconnectSecondsLeft => 0;
    public string? ReplayPath { get; private set; }
    public float Interpolation => State == SessionState.Running ? (float)(_accumulator / _stepSeconds) : 1;

    public SessionState State => _left ? SessionState.Ended
        : Simulation.World.Finished ? SessionState.Ended
        : Simulation.World.PausedBy >= 0 ? SessionState.Paused
        : SessionState.Running;

    public event Action? Stepped;
    public event Action<ChatMessage>? ChatReceived;
    public event Action<Beacon>? BeaconReceived;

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
        if (State == SessionState.Ended)
        {
            return;
        }
        _accumulator = Math.Min(_accumulator + deltaSeconds, _stepSeconds * MaxStepsPerUpdate);
        while (_accumulator >= _stepSeconds && State != SessionState.Ended)
        {
            _accumulator -= _stepSeconds;
            List<GameCommand> commands = _pending;
            _pending = [];
            Simulation.Step(commands);
            _record?.Add(new Frame { Step = _record.StepCount, Commands = commands });
            Stepped?.Invoke();
            if (Simulation.World.Finished)
            {
                SaveReplay();
            }
        }
    }

    public void Leave()
    {
        SaveReplay();
        _left = true;
    }

    private void SaveReplay()
    {
        if (_record is not null)
        {
            ReplayPath ??= ReplayFile.Save(_context!, Simulation, _record);
        }
    }
}
