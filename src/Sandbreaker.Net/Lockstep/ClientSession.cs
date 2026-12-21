using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net;

/// <summary>
/// The match on a computer that joined. It runs the steps that the host sends and keeps a few of
/// them waiting, so that an uneven connection does not make the picture stutter. The number that
/// wait adapts to the connection: one on a local network, more when packets arrive late.
/// If the connection breaks it tries to get back in by itself.
/// </summary>
public sealed class ClientSession : NetworkSession
{
    private const int MinBuffer = 1;
    private const int MaxBuffer = 8;

    /// <summary>With this many steps waiting the match is far behind and runs them as fast as it can.</summary>
    private const int CatchUpAt = MaxBuffer + 12;
    private const int CatchUpStepsPerUpdate = 10;

    private const double SecondsBeforeSmallerBuffer = 15;
    private const double VisibleStall = 0.4;
    private const double AckInterval = 1;
    private const double AttemptLimit = 6;
    private const double AttemptPause = 1;

    private readonly Func<ITransport> _connect;
    private readonly ulong _ticket;
    private readonly Queue<Frame> _frames = [];

    /// <summary>Null between two attempts to reconnect.</summary>
    private ITransport? _transport;
    private StatusMessage _status = new();
    private int _buffer = MinBuffer;
    private double _stalled;
    private double _smooth;
    private double _silence;
    private double _untilAck;

    private bool _reconnecting;
    private double _lostFor;
    private double _attemptAge;

    private ClientSession(GameContext context, Simulation.Simulation simulation, int seat, MatchRecord record,
        ulong ticket, ITransport transport, Func<ITransport> connect) : base(context, simulation, seat, record)
    {
        _ticket = ticket;
        _connect = connect;
        Attach(transport);
        Send(new LoadedMessage());
    }

    /// <summary>A new match from the lobby.</summary>
    internal static ClientSession Begin(GameContext context, MatchSettings settings, int seat, ulong ticket,
        ITransport transport, Func<ITransport> connect)
    {
        var simulation = new Simulation.Simulation(context.Data, MapOf(context, settings), settings);
        return new ClientSession(context, simulation, seat, new MatchRecord(settings), ticket, transport, connect);
    }

    /// <summary>A running match, for a player whose game was closed.</summary>
    internal static ClientSession Resume(GameContext context, RejoinMessage rejoin, ulong ticket,
        ITransport transport, Func<ITransport> connect)
    {
        var simulation = global::Sandbreaker.Simulation.Simulation.Load(
            context.Data, MapOf(context, rejoin.Settings), rejoin.Settings, Compression.Unpack(rejoin.Snapshot));
        var record = MatchRecord.Restore(rejoin.Settings, rejoin.Frames, rejoin.NextStep);
        return new ClientSession(context, simulation, rejoin.Seat, record, ticket, transport, connect);
    }

    private static Simulation.Data.MapData MapOf(GameContext context, MatchSettings settings) =>
        context.FindMap(settings.MapId) ?? throw new InvalidDataException($"Unknown map '{settings.MapId}'.");

    public override SessionState State =>
        IsDesynced ? SessionState.Desynced
        : HasLeft || Simulation.World.Finished ? SessionState.Ended
        : CloseReason != NetError.None ? SessionState.HostLost
        : _reconnecting ? SessionState.WaitingForReconnect
        : HostIsWaiting ? _status.State
        : NextStep == 0 || _stalled > VisibleStall ? SessionState.WaitingForPlayers
        : Simulation.World.PausedBy >= 0 ? SessionState.Paused
        : SessionState.Running;

    public override double ReconnectSecondsLeft =>
        _reconnecting ? Math.Max(0, ReconnectLimit - _lostFor)
        : State == SessionState.WaitingForReconnect ? _status.ReconnectMilliseconds / 1000.0
        : 0;

    public override IReadOnlyList<int> MissingSeats =>
        _reconnecting ? [LocalSeat] : HostIsWaiting ? _status.MissingSeats : [];

    /// <summary>The steps before the stop still have to be shown.</summary>
    private bool HostIsWaiting =>
        _frames.Count == 0 && _status.State is SessionState.WaitingForPlayers or SessionState.WaitingForReconnect;

    public override int PingOf(int seat) => (uint)seat < (uint)_status.Pings.Length ? _status.Pings[seat] : -1;

    public override void Submit(GameCommand command)
    {
        if (!IsOver)
        {
            command.Seat = LocalSeat;
            Send(new CommandMessage { Command = command });
        }
    }

    public override void SendChat(string text, bool teamOnly) =>
        Send(new ChatMessagePacket { TeamOnly = teamOnly, Text = Message.CleanText(text, Message.MaxChatLength) });

    public override void SendBeacon(int x, int y) => Send(new BeaconMessage { X = x, Y = y });

    public override void Update(double deltaSeconds)
    {
        if (HasLeft)
        {
            return;
        }
        _transport?.Poll();
        if (IsOver)
        {
            return;
        }
        if (_reconnecting)
        {
            Reconnect(deltaSeconds);
        }
        else
        {
            _silence += deltaSeconds;
            if (_silence > SilenceLimit)
            {
                LoseConnection();
            }
        }
        Advance(deltaSeconds);
    }

    protected override void OnLeave()
    {
        Send(new LeaveMessage());
        Detach();
    }

    protected override void ReportChecksum(int step, ulong hash) => Send(new ChecksumMessage { Step = step, Hash = hash });

    private void Advance(double deltaSeconds)
    {
        int before = NextStep;
        _untilAck -= deltaSeconds;
        for (int i = 0; i < CatchUpStepsPerUpdate && _frames.Count > CatchUpAt && !IsOver; i++)
        {
            RunStep(_frames.Dequeue());
        }

        // Run a little faster or slower to keep the wanted number of steps waiting.
        double pace = 1 + Math.Clamp((_frames.Count - _buffer) * 0.05, -0.1, 0.5);
        Accumulator += deltaSeconds * pace;
        while (Accumulator >= StepSeconds && _frames.Count > 0 && !IsOver)
        {
            Accumulator -= StepSeconds;
            RunStep(_frames.Dequeue());
        }
        AdaptBuffer(deltaSeconds);
        if (NextStep != before || _untilAck <= 0)
        {
            // Also a sign of life while the match stands still.
            _untilAck = AckInterval;
            Send(new AckMessage { NextStep = NextStep });
        }
    }

    private void AdaptBuffer(double deltaSeconds)
    {
        if (Accumulator < StepSeconds)
        {
            _stalled = 0;
            _smooth += deltaSeconds;
            if (_smooth > SecondsBeforeSmallerBuffer)
            {
                _smooth = 0;
                _buffer = Math.Max(MinBuffer, _buffer - 1);
            }
            return;
        }
        // It was time for a step, but there was none.
        Accumulator = StepSeconds;
        if (NextStep == 0 || _reconnecting || HostIsWaiting)
        {
            return;
        }
        if (_stalled == 0)
        {
            _buffer = Math.Min(MaxBuffer, _buffer + 1);
        }
        _smooth = 0;
        _stalled += deltaSeconds;
    }

    private void Send(Message message)
    {
        if (!_reconnecting)
        {
            _transport?.Send(ITransport.HostPeer, message.ToPacket());
        }
    }

    private void Attach(ITransport transport)
    {
        _transport = transport;
        transport.PeerConnected += OnConnected;
        transport.PeerDisconnected += OnDisconnected;
        transport.PacketReceived += OnPacket;
    }

    private void Detach()
    {
        if (_transport is { } transport)
        {
            _transport = null;
            transport.PeerConnected -= OnConnected;
            transport.PeerDisconnected -= OnDisconnected;
            transport.PacketReceived -= OnPacket;
            transport.Dispose();
        }
    }

    private void LoseConnection()
    {
        Detach();
        _reconnecting = true;
        _lostFor = 0;
        _attemptAge = 0;
    }

    private void Reconnect(double deltaSeconds)
    {
        _lostFor += deltaSeconds;
        _attemptAge += deltaSeconds;
        if (_lostFor >= ReconnectLimit)
        {
            Detach();
            CloseWith(NetError.ConnectionLost);
        }
        else if (_transport is null && _attemptAge >= AttemptPause)
        {
            _attemptAge = 0;
            Attach(_connect());
        }
        else if (_transport is not null && _attemptAge >= AttemptLimit)
        {
            Detach();
            _attemptAge = 0;
        }
    }

    // Steps that have arrived but not run yet count as received.
    private void OnConnected(int peer) => _transport!.Send(ITransport.HostPeer,
        HelloMessage.For(Context, "", _ticket, NextStep + _frames.Count).ToPacket());

    private void OnDisconnected(int peer)
    {
        if (_reconnecting)
        {
            Detach();
            _attemptAge = 0;
        }
        else if (!IsOver)
        {
            LoseConnection();
        }
    }

    private void OnPacket(int peer, byte[] packet)
    {
        _silence = 0;
        try
        {
            Handle(Message.Parse(packet));
        }
        catch (InvalidDataException)
        {
            Detach();
            CloseWith(NetError.ProtocolError);
        }
    }

    private void Handle(Message message)
    {
        switch (message)
        {
            case FrameMessage { Frame: var frame }:
                Receive(frame);
                break;
            case StatusMessage status:
                _status = status;
                break;
            case RejoinMessage rejoin:
                CatchUp(rejoin);
                break;
            case DesyncMessage desync:
                StopForDesync(desync.Step);
                break;
            case ChatMessagePacket chat:
                RaiseChat(chat.Seat, chat.TeamOnly, chat.Text);
                break;
            case BeaconMessage beacon:
                RaiseBeacon(beacon.Seat, beacon.X, beacon.Y);
                break;
            case ClosedMessage closed when !IsOver:
                RunAll();
                Detach();
                CloseWith(closed.Error);
                break;
        }
    }

    private void Receive(Frame frame)
    {
        if (frame.Step != NextStep + _frames.Count)
        {
            throw new InvalidDataException($"Step {frame.Step} arrived out of order.");
        }
        _frames.Enqueue(frame);
        _status.State = SessionState.Running;
    }

    /// <summary>The match has ended on the host. Show it to its end here as well.</summary>
    private void RunAll()
    {
        while (_frames.Count > 0 && !IsOver)
        {
            RunStep(_frames.Dequeue());
        }
    }

    private void CatchUp(RejoinMessage rejoin)
    {
        if (!_reconnecting)
        {
            throw new InvalidDataException("Unexpected rejoin.");
        }
        int next = 0;
        for (int step = NextStep + _frames.Count; step < rejoin.NextStep; step++)
        {
            bool hasCommands = next < rejoin.Frames.Count && rejoin.Frames[next].Step == step;
            _frames.Enqueue(hasCommands ? rejoin.Frames[next++] : new Frame { Step = step });
        }
        _reconnecting = false;
        _silence = 0;
        _status = new StatusMessage();
        Send(new LoadedMessage());
    }
}
