using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net;

/// <summary>
/// The match on the host. It runs on time and does not wait for commands: a command from a client
/// goes into the first step after it arrives. The host only stops when a player is lost or has
/// fallen far behind.
/// </summary>
public sealed class HostSession : NetworkSession
{
    private const int MaxStepsPerUpdate = 5;

    /// <summary>How many steps a client may be behind before everyone waits.</summary>
    private const int MaxLag = 3 * WorldMath.TicksPerSecond;

    /// <summary>Longest time to wait for a computer to set up the match before it counts as lost.</summary>
    private const double LoadLimit = 60;

    /// <summary>Most steps that the commands of the host are held back to be as slow as the others'.</summary>
    private const int MaxOwnDelay = 3;
    private const double StatusInterval = 0.25;
    private const int KeptChecksums = 60;

    private readonly ITransport _transport;
    private readonly PeerGuard _guard = new();
    private readonly List<Remote> _remotes;
    private readonly List<GameCommand> _incoming = [];
    private readonly Queue<(int Step, GameCommand Command)> _own = [];
    private readonly Dictionary<int, ulong> _checksums = [];
    private readonly Queue<int> _checksumSteps = [];
    private readonly MatchReporter _reporter;
    private double _untilStatus;

    internal sealed record Seat(int Index, int Peer, ulong Ticket);

    /// <summary>A human on another computer.</summary>
    private sealed class Remote(Seat seat)
    {
        public int Seat { get; } = seat.Index;
        public ulong Ticket { get; } = seat.Ticket;
        public int Peer = seat.Peer;
        public bool Connected = true;
        public bool Loaded;
        /// <summary>The seat now belongs to a computer opponent.</summary>
        public bool Gone;
        public int NextStep;
        public double Silence;
        public double LostFor;
        public int Ping = -1;
    }

    internal HostSession(GameContext context, MatchSettings settings, int localSeat, ITransport transport, IEnumerable<Seat> seats)
        : base(context, new Simulation.Simulation(context.Data, context.FindMap(settings.MapId)!, settings), localSeat, new MatchRecord(settings))
    {
        _transport = transport;
        _remotes = [.. seats.Select(seat => new Remote(seat))];
        _reporter = new MatchReporter(context, settings, Simulation, transport);
        _transport.PacketReceived += OnPacket;
        _transport.PeerDisconnected += OnDisconnected;
    }

    public override SessionState State =>
        IsDesynced ? SessionState.Desynced
        : IsOver ? SessionState.Ended
        : LostRemotes().Any() ? SessionState.WaitingForReconnect
        : SlowRemotes().Any() ? SessionState.WaitingForPlayers
        : Simulation.World.PausedBy >= 0 ? SessionState.Paused
        : SessionState.Running;

    public override double ReconnectSecondsLeft =>
        IsOver ? 0 : LostRemotes().Select(remote => ReconnectLimit - remote.LostFor).DefaultIfEmpty(0).Min();

    public override IReadOnlyList<int> MissingSeats => State switch
    {
        SessionState.WaitingForReconnect => [.. LostRemotes().Select(remote => remote.Seat)],
        SessionState.WaitingForPlayers => [.. SlowRemotes().Select(remote => remote.Seat)],
        _ => [],
    };

    public override int PingOf(int seat) =>
        seat == LocalSeat ? 0 : _remotes.Find(remote => remote.Seat == seat && remote.Connected)?.Ping ?? -1;

    public override void Submit(GameCommand command)
    {
        if (!IsOver)
        {
            command.Seat = LocalSeat;
            _own.Enqueue((NextStep + OwnDelay(), command));
        }
    }

    public override void SendChat(string text, bool teamOnly) => PassOnChat(LocalSeat, teamOnly, text);
    public override void SendBeacon(int x, int y) => PassOnBeacon(LocalSeat, x, y);

    public override void Update(double deltaSeconds)
    {
        if (HasLeft)
        {
            return;
        }
        _guard.Update(deltaSeconds);
        _transport.Poll();
        if (!IsOver)
        {
            WatchConnections(deltaSeconds);
            Advance(deltaSeconds);
        }
        _untilStatus -= deltaSeconds;
        if (_untilStatus <= 0)
        {
            _untilStatus = StatusInterval;
            SendStatus();
        }
    }

    protected override void OnLeave()
    {
        _reporter.Finish("left");
        foreach (Remote remote in _remotes.Where(remote => remote.Connected))
        {
            Refuse(remote.Peer, NetError.HostLeft);
        }
        _transport.Dispose();
    }

    protected override void ReportChecksum(int step, ulong hash)
    {
        _checksums[step] = hash;
        _checksumSteps.Enqueue(step);
        if (_checksumSteps.Count > KeptChecksums)
        {
            _checksums.Remove(_checksumSteps.Dequeue());
        }
    }

    private void Advance(double deltaSeconds)
    {
        if (LostRemotes().Any() || SlowRemotes().Any())
        {
            Accumulator = Math.Min(Accumulator, StepSeconds);
            return;
        }
        Accumulator = Math.Min(Accumulator + deltaSeconds, StepSeconds * MaxStepsPerUpdate);
        while (Accumulator >= StepSeconds && !IsOver)
        {
            Accumulator -= StepSeconds;
            var frame = new Frame { Step = NextStep, Commands = [.. _incoming] };
            _incoming.Clear();
            while (_own.TryPeek(out var own) && own.Step <= NextStep)
            {
                frame.Commands.Add(_own.Dequeue().Command);
            }
            SendToAll(new FrameMessage { Frame = frame });
            RunStep(frame);
            _reporter.AfterStep();
        }
    }

    /// <summary>The host would otherwise have an advantage: its own commands need no journey.</summary>
    private int OwnDelay()
    {
        int[] pings = [.. _remotes.Where(remote => remote.Connected && remote.Ping >= 0).Select(remote => remote.Ping)];
        return pings.Length == 0 ? 0 : Math.Clamp((int)Math.Round(pings.Average() / 1000 / StepSeconds), 0, MaxOwnDelay);
    }

    private IEnumerable<Remote> LostRemotes() =>
        _remotes.Where(remote => !remote.Connected && !remote.Gone && !Simulation.World.Players[remote.Seat].Eliminated);

    private IEnumerable<Remote> SlowRemotes() =>
        _remotes.Where(remote => remote.Connected && (!remote.Loaded || NextStep - remote.NextStep > MaxLag));

    private void WatchConnections(double deltaSeconds)
    {
        foreach (Remote remote in _remotes)
        {
            if (remote.Connected)
            {
                remote.Silence += deltaSeconds;
                if (remote.Silence > (remote.Loaded ? SilenceLimit : LoadLimit))
                {
                    _transport.Disconnect(remote.Peer);
                    Lose(remote);
                }
            }
            else if (!remote.Gone)
            {
                remote.LostFor += deltaSeconds;
                if (remote.LostFor >= ReconnectLimit)
                {
                    TakeOver(remote);
                }
            }
        }
    }

    private void Lose(Remote remote)
    {
        _guard.Forget(remote.Peer);
        remote.Connected = false;
        remote.LostFor = 0;
        remote.Ping = -1;
        _untilStatus = 0;
    }

    /// <summary>A computer opponent continues for a player who does not come back.</summary>
    private void TakeOver(Remote remote)
    {
        remote.Gone = true;
        if (Simulation.World.Players[remote.Seat].Eliminated)
        {
            return;
        }
        _incoming.Add(new GameCommand
        {
            Type = CommandType.TakeOver, Seat = GameCommand.HostSeat, TargetId = remote.Seat, Amount = (int)Controller.AiNormal,
        });
        if (Simulation.World.PausedBy == remote.Seat)
        {
            _incoming.Add(new GameCommand { Type = CommandType.ForceResume, Seat = GameCommand.HostSeat });
        }
    }

    private void SendStatus()
    {
        foreach (Remote remote in _remotes.Where(remote => remote.Connected))
        {
            remote.Ping = _transport.PingOf(remote.Peer);
        }
        SendToAll(new StatusMessage
        {
            State = State,
            ReconnectMilliseconds = (int)(ReconnectSecondsLeft * 1000),
            MissingSeats = [.. MissingSeats],
            Pings = [.. Enumerable.Range(0, MatchSettings.SeatCount).Select(PingOf)],
        });
    }

    private void SendToAll(Message message)
    {
        byte[] packet = message.ToPacket();
        foreach (Remote remote in _remotes)
        {
            // A computer that is still loading keeps the packets waiting in its connection.
            if (remote.Connected)
            {
                _transport.Send(remote.Peer, packet);
            }
        }
    }

    private void Refuse(int peer, NetError error)
    {
        _transport.Send(peer, new ClosedMessage { Error = error }.ToPacket());
        _transport.Disconnect(peer);
    }

    private Remote? RemoteOf(int peer) => _remotes.Find(remote => remote.Connected && remote.Peer == peer);

    private void OnDisconnected(int peer)
    {
        _guard.Forget(peer);
        if (RemoteOf(peer) is { } remote)
        {
            Lose(remote);
        }
    }

    private void OnPacket(int peer, byte[] packet)
    {
        Remote? remote = RemoteOf(peer);
        if (!_guard.TryParse(peer, packet, out Message? message))
        {
            CheckStrikes(peer, remote);
            return;
        }
        if (message is HelloMessage hello)
        {
            if (remote is null)
            {
                Readmit(peer, hello);
            }
            return;
        }
        if (remote is null)
        {
            return;
        }
        remote.Silence = 0;
        switch (message)
        {
            case LoadedMessage:
                remote.Loaded = true;
                break;
            case CommandMessage { Command: var command }:
                // The sender only ever speaks for its own seat. The simulation refuses orders for
                // units and buildings that the seat does not own.
                command.Seat = remote.Seat;
                if (command.Type is CommandType.TakeOver or CommandType.ForceResume)
                {
                    _guard.Strike(peer);
                    CheckStrikes(peer, remote);
                }
                else if (!IsOver)
                {
                    _incoming.Add(command);
                }
                break;
            case AckMessage ack when ack.NextStep >= remote.NextStep && ack.NextStep <= NextStep:
                remote.NextStep = ack.NextStep;
                break;
            case ChecksumMessage checksum:
                Compare(checksum);
                break;
            case ChatMessagePacket chat:
                PassOnChat(remote.Seat, chat.TeamOnly, chat.Text);
                break;
            case BeaconMessage beacon:
                PassOnBeacon(remote.Seat, beacon.X, beacon.Y);
                break;
            case LeaveMessage:
                _transport.Disconnect(peer);
                Lose(remote);
                if (!IsOver)
                {
                    TakeOver(remote);
                }
                break;
        }
    }

    private void CheckStrikes(int peer, Remote? remote)
    {
        if (!_guard.IsHopeless(peer))
        {
            return;
        }
        Refuse(peer, NetError.ProtocolError);
        _guard.Forget(peer);
        if (remote is not null)
        {
            Lose(remote);
        }
    }

    /// <summary>Lets a lost player back into the match, or turns a stranger away.</summary>
    private void Readmit(int peer, HelloMessage hello)
    {
        Remote? remote = _remotes.Find(item => item.Ticket == hello.Ticket && !item.Gone);
        NetError error =
            hello.Version != Context.Version ? NetError.VersionMismatch
            : hello.Game != Context.Game ? NetError.OtherGame
            : hello.DataHash != Context.Data.ContentHash ? NetError.BalanceMismatch
            : !hello.Maps.Split('\n').Contains(HelloMessage.MapKey(Simulation.Map)) ? NetError.MapMismatch
            : remote is null || IsDesynced || hello.NextStep > NextStep ? NetError.MatchInProgress
            : NetError.None;
        if (error != NetError.None)
        {
            Refuse(peer, error);
            return;
        }
        if (remote!.Connected)
        {
            // The player noticed the broken connection before the host did.
            _transport.Disconnect(remote.Peer);
            _guard.Forget(remote.Peer);
        }
        bool needsAll = hello.NextStep < 0;
        remote.Peer = peer;
        remote.Connected = true;
        remote.Loaded = false;
        remote.Silence = 0;
        remote.NextStep = needsAll ? NextStep : hello.NextStep;
        _transport.Send(peer, new RejoinMessage
        {
            Seat = remote.Seat,
            Settings = Record.Settings,
            Snapshot = needsAll ? Compression.Pack(Simulation.Save()) : [],
            NextStep = NextStep,
            Frames = needsAll ? Record.Frames : Record.FramesFrom(hello.NextStep),
        }.ToPacket());
        _untilStatus = 0;
    }

    private void Compare(ChecksumMessage checksum)
    {
        if (!IsDesynced && _checksums.TryGetValue(checksum.Step, out ulong own) && own != checksum.Hash)
        {
            SendToAll(new DesyncMessage { Step = checksum.Step });
            StopForDesync(checksum.Step);
            _reporter.Finish("desync");
        }
    }

    private void PassOnChat(int seat, bool teamOnly, string text)
    {
        string clean = Message.CleanText(text, Message.MaxChatLength);
        if (clean.Length == 0)
        {
            return;
        }
        byte[] packet = new ChatMessagePacket { Seat = seat, TeamOnly = teamOnly, Text = clean }.ToPacket();
        foreach (Remote remote in _remotes.Where(remote => remote.Connected && (!teamOnly || AreAllies(seat, remote.Seat))))
        {
            _transport.Send(remote.Peer, packet);
        }
        if (!teamOnly || AreAllies(seat, LocalSeat))
        {
            RaiseChat(seat, teamOnly, clean);
        }
    }

    private void PassOnBeacon(int seat, int x, int y)
    {
        x = Math.Clamp(x, 0, Simulation.World.Width * WorldMath.TileSize - 1);
        y = Math.Clamp(y, 0, Simulation.World.Height * WorldMath.TileSize - 1);
        byte[] packet = new BeaconMessage { Seat = seat, X = x, Y = y }.ToPacket();
        foreach (Remote remote in _remotes.Where(remote => remote.Connected && AreAllies(seat, remote.Seat)))
        {
            _transport.Send(remote.Peer, packet);
        }
        if (AreAllies(seat, LocalSeat))
        {
            RaiseBeacon(seat, x, y);
        }
    }

    private bool AreAllies(int seatA, int seatB) => Simulation.World.AreAllies(seatA, seatB);
}
