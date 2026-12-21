using System.Text;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;

namespace Sandbreaker.Net;

/// <summary>
/// What the host and the clients of a network match have in common. The host decides which
/// commands belong to which step and sends every step to everyone. All computers run the same
/// steps, so they only need to exchange commands and, once per second, a checksum.
/// </summary>
public abstract class NetworkSession : IMatchSession
{
    /// <summary>Longest time the match waits for a lost player.</summary>
    public const double ReconnectLimit = 60;

    /// <summary>A connection without any packets for this long counts as lost.</summary>
    protected const double SilenceLimit = 8;

    private const int ChecksumInterval = WorldMath.TicksPerSecond;
    private const int KeptSnapshots = 8;

    private readonly Queue<(int Step, byte[] State)> _snapshots = [];
    private bool _finishedHandled;

    protected GameContext Context { get; }
    internal MatchRecord Record { get; }

    /// <summary>The step that runs next. Goes on while the match is paused, unlike World.Tick.</summary>
    protected int NextStep => Record.StepCount;
    protected double StepSeconds { get; }
    protected double Accumulator { get; set; }
    protected bool HasLeft { get; private set; }
    protected bool IsDesynced { get; private set; }

    /// <summary>True when no more steps will ever run on this computer.</summary>
    protected bool IsOver => HasLeft || IsDesynced || CloseReason != NetError.None || Simulation.World.Finished;

    internal NetworkSession(GameContext context, Simulation.Simulation simulation, int localSeat, MatchRecord record)
    {
        Context = context;
        Simulation = simulation;
        LocalSeat = localSeat;
        Record = record;
        StepSeconds = StepClock.SecondsPerStep(record.Settings);
    }

    public Simulation.Simulation Simulation { get; }
    public int LocalSeat { get; }
    public abstract SessionState State { get; }
    public abstract double ReconnectSecondsLeft { get; }
    public abstract IReadOnlyList<int> MissingSeats { get; }
    public string? ReplayPath { get; private set; }
    public string? DesyncLogPath { get; private set; }

    public NetError CloseReason { get; private set; }

    /// <summary>Holds still at the last step while the match stands still.</summary>
    public float Interpolation => IsOver || Simulation.World.PausedBy >= 0
        ? 1
        : (float)Math.Clamp(Accumulator / StepSeconds, 0, 1);

    public event Action? Stepped;
    public event Action<ChatMessage>? ChatReceived;
    public event Action<Beacon>? BeaconReceived;

    public abstract int PingOf(int seat);
    public abstract void Submit(GameCommand command);
    public abstract void SendChat(string text, bool teamOnly);
    public abstract void SendBeacon(int x, int y);
    public abstract void Update(double deltaSeconds);

    public void Leave()
    {
        if (HasLeft)
        {
            return;
        }
        SaveReplay();
        HasLeft = true;
        OnLeave();
    }

    protected abstract void OnLeave();

    /// <summary>Hands a checksum of this computer to the host.</summary>
    protected abstract void ReportChecksum(int step, ulong hash);

    internal void RunStep(Frame frame)
    {
        Simulation.Step(frame.Commands);
        Record.Add(frame);
        if (frame.Step % ChecksumInterval == 0)
        {
            // The log needs the state from the step that differed, and by the time anybody knows
            // that it did, the computers have moved on by different amounts.
            _snapshots.Enqueue((frame.Step, Simulation.Save()));
            if (_snapshots.Count > KeptSnapshots)
            {
                _snapshots.Dequeue();
            }
            ReportChecksum(frame.Step, Simulation.Checksum());
        }
        Stepped?.Invoke();
        if (Simulation.World.Finished && !_finishedHandled)
        {
            _finishedHandled = true;
            SaveReplay();
        }
    }

    protected void CloseWith(NetError reason)
    {
        if (CloseReason == NetError.None)
        {
            SaveReplay();
            CloseReason = reason;
        }
    }

    protected void StopForDesync(int step)
    {
        if (IsDesynced)
        {
            return;
        }
        IsDesynced = true;
        SaveReplay();
        DesyncLogPath = Context.Save("logs", $"_desync_seat{LocalSeat}.txt", Encoding.UTF8.GetBytes(DescribeDesync(step)));
    }

    protected void RaiseChat(int seat, bool teamOnly, string text) => ChatReceived?.Invoke(new ChatMessage(seat, teamOnly, text));
    protected void RaiseBeacon(int seat, int x, int y) => BeaconReceived?.Invoke(new Beacon(seat, x, y));

    private void SaveReplay() => ReplayPath ??= ReplayFile.Save(Context, Simulation, Record);

    /// <summary>
    /// A text that starts the same on every computer up to the seat number, so that two logs can be
    /// compared with any diff tool. The first differing line is the first field that went wrong.
    /// </summary>
    private string DescribeDesync(int step)
    {
        var text = new StringBuilder();
        text.Append("Sandbreaker desync log\n")
            .Append("version=").Append(Context.Version).Append('\n')
            .Append("balance=").Append(Context.Data.ContentHash).Append('\n')
            .Append("map=").Append(Simulation.Map.Id).Append(' ').Append(Simulation.Map.ContentHash).Append('\n')
            .Append("seed=").Append(Record.Settings.Seed).Append('\n')
            .Append("step=").Append(step).Append('\n')
            .Append("seat=").Append(LocalSeat).Append('\n');

        text.Append("\n# Commands\n");
        foreach (Frame frame in Record.Frames.Where(frame => frame.Step <= step))
        {
            foreach (GameCommand command in frame.Commands)
            {
                text.Append(frame.Step).Append(": seat ").Append(command.Seat).Append(' ').Append(command.Type)
                    .Append(" x=").Append(command.X).Append(" y=").Append(command.Y)
                    .Append(" target=").Append(command.TargetId).Append(" type=").Append(command.TypeIndex)
                    .Append(" amount=").Append(command.Amount)
                    .Append(" units=").AppendJoin(',', command.UnitIds).Append('\n');
            }
        }

        text.Append("\n# State after the step\n");
        byte[]? state = _snapshots.Where(item => item.Step == step).Select(item => item.State).FirstOrDefault();
        if (state is null)
        {
            text.Append("not available, showing the current state after step ").Append(NextStep - 1).Append('\n')
                .Append(Simulation.Dump());
        }
        else
        {
            text.Append(global::Sandbreaker.Simulation.Simulation
                .Load(Context.Data, Simulation.Map, Record.Settings, state).Dump());
        }
        return text.ToString();
    }
}
