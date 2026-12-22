using System.Security.Cryptography;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net;

/// <summary>The lobby on the computer that hosts the match.</summary>
public sealed class HostLobby : Lobby
{
    private const double CountdownLength = 3;
    private const double PingInterval = 1;

    private readonly ITransport _transport;
    private readonly LanAnnouncer? _announcer;
    private readonly PeerGuard _guard = new();
    private readonly Client?[] _clients = new Client?[MatchSettings.SeatCount];
    private double _countdown;
    private double _untilPing;

    /// <summary>A computer that has been given a seat.</summary>
    private sealed record Client(int Peer, ulong Ticket, HashSet<string> Maps);

    /// <param name="transport">A listening transport. The lobby, and then the match, owns it.</param>
    /// <param name="announcer">Makes the lobby visible on the local network. The lobby owns it.</param>
    public HostLobby(GameContext context, ITransport transport, string playerName, string mapId, LanAnnouncer? announcer = null)
        : base(context)
    {
        _transport = transport;
        _announcer = announcer;
        _transport.PacketReceived += OnPacket;
        _transport.PeerDisconnected += OnDisconnected;

        MapData map = context.FindMap(mapId) ?? throw new ArgumentException($"Unknown map '{mapId}'.", nameof(mapId));
        State.Settings.MapId = map.Id;
        State.Settings.StartingCredits = context.Data.Rules.Economy.DefaultStartingCredits;
        for (int seat = 0; seat < State.Seats.Length; seat++)
        {
            State.Settings.Seats[seat].Color = seat;
            State.Settings.Seats[seat].Team = seat;
            State.Settings.Seats[seat].StartPosition = seat;
            State.Seats[seat].Open = seat < map.MaxPlayers;
        }
        LocalSeat = 0;
        State.Seats[0].IsHost = true;
        Occupy(0, playerName);
    }

    public override bool IsHost => true;

    private MapData Map => Context.FindMap(State.Settings.MapId)!;

    /// <summary>
    /// Changes the map. Returns false when it has too few places for the humans in the lobby, or
    /// when one of them does not have it. Computer opponents that do not fit are removed.
    /// </summary>
    public bool SetMap(string mapId)
    {
        MapData? map = Context.FindMap(mapId);
        if (map is null || Humans().Count() > map.MaxPlayers
            || _clients.Any(client => client is not null && !client.Maps.Contains(HelloMessage.MapKey(map))))
        {
            return false;
        }
        State.Settings.MapId = mapId;
        for (int seat = State.Seats.Length - 1; seat >= 0 && UsedSeats() > map.MaxPlayers; seat--)
        {
            if (!State.IsHuman(seat))
            {
                Vacate(seat, open: false);
            }
        }
        for (int seat = 0; seat < State.Seats.Length && UsedSeats() < map.MaxPlayers; seat++)
        {
            if (!IsUsed(seat))
            {
                Vacate(seat, open: true);
            }
        }
        AssignStartPositions(map);
        RulesChanged();
        return true;
    }

    public void SetCredits(int credits)
    {
        if (Context.Data.Rules.Economy.StartingCreditOptions.Contains(credits))
        {
            State.Settings.StartingCredits = credits;
            RulesChanged();
        }
    }

    public void SetSpeed(int percent)
    {
        State.Settings.GameSpeedPercent = Math.Clamp(percent, 50, 200);
        RulesChanged();
    }

    public void SetSandBeast(bool enabled)
    {
        State.Settings.SandBeastEnabled = enabled;
        RulesChanged();
    }

    /// <summary>
    /// Opens or closes a seat, or puts a computer opponent in it. Returns false for the seat of a
    /// human (use <see cref="Kick"/>) and when the map has no more places.
    /// </summary>
    public bool SetSeat(int seat, SeatKind kind)
    {
        if (State.IsHuman(seat) || (kind != SeatKind.Closed && !IsUsed(seat) && UsedSeats() >= Map.MaxPlayers))
        {
            return false;
        }
        Vacate(seat, open: kind == SeatKind.Open);
        if (kind >= SeatKind.AiEasy)
        {
            State.Settings.Seats[seat].Controller = kind switch
            {
                SeatKind.AiEasy => Controller.AiEasy,
                SeatKind.AiNormal => Controller.AiNormal,
                _ => Controller.AiHard,
            };
            Sides.Join(State.Settings, seat, Context.Data);
        }
        AssignStartPositions(Map);
        RulesChanged();
        return true;
    }

    /// <summary>Changes a setting of a computer opponent, which cannot choose for itself.</summary>
    public void SetAiFaction(int seat, int faction) => ChangeAi(seat, SeatField.Faction, faction);
    public void SetAiTeam(int seat, int team) => ChangeAi(seat, SeatField.Team, team);
    public void SetAiColor(int seat, int color) => ChangeAi(seat, SeatField.Color, color);
    public void SetAiStartPosition(int seat, int position) => ChangeAi(seat, SeatField.StartPosition, position);

    public void Kick(int seat)
    {
        if (_clients[seat] is { } client)
        {
            Refuse(client.Peer, NetError.Kicked);
            Remove(seat);
        }
    }

    public override void SetName(string name)
    {
        Rename(LocalSeat, name);
        Publish();
    }

    public override void SendChat(string text) => PassOnChat(LocalSeat, text);

    internal override void RequestChange(SeatField field, int value) => Change(LocalSeat, field, value);

    protected override void OnUpdate(double deltaSeconds)
    {
        _guard.Update(deltaSeconds);
        _transport.Poll();
        _untilPing -= deltaSeconds;
        if (_untilPing <= 0)
        {
            _untilPing = PingInterval;
            for (int seat = 0; seat < _clients.Length; seat++)
            {
                State.Seats[seat].Ping = _clients[seat] is { } client ? _transport.PingOf(client.Peer) : seat == LocalSeat ? 0 : -1;
            }
            Publish();
        }
        _announcer?.Update(new LanGame(
            State.Settings.Seats[LocalSeat].Name, State.Settings.MapId, Humans().Count(),
            State.Seats.Count(seat => seat.Open), Context.Version, Context.Game));
        UpdateCountdown(deltaSeconds);
    }

    protected override void OnLeave()
    {
        foreach (Client? client in _clients)
        {
            if (client is not null)
            {
                Refuse(client.Peer, NetError.HostLeft);
            }
        }
        _announcer?.Dispose();
        _transport.Dispose();
    }

    private void UpdateCountdown(double deltaSeconds)
    {
        if (State.CountdownMilliseconds < 0)
        {
            return;
        }
        _countdown -= deltaSeconds;
        State.CountdownMilliseconds = Math.Max(0, (int)(_countdown * 1000));
        if (_countdown <= 0)
        {
            StartMatch();
        }
    }

    private void StartMatch()
    {
        State.Settings.Seed = BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(8));
        MatchSettings settings = MatchSettings.FromBytes(State.Settings.ToBytes());
        byte[] packet = new StartMessage { Settings = settings }.ToPacket();
        var players = new List<HostSession.Seat>();
        for (int seat = 0; seat < _clients.Length; seat++)
        {
            if (_clients[seat] is { } client)
            {
                _transport.Send(client.Peer, packet);
                players.Add(new HostSession.Seat(seat, client.Peer, client.Ticket));
            }
        }
        _transport.PacketReceived -= OnPacket;
        _transport.PeerDisconnected -= OnDisconnected;
        _announcer?.Dispose();
        BeginMatch(new HostSession(Context, settings, LocalSeat, _transport, players));
    }

    private void OnDisconnected(int peer)
    {
        _guard.Forget(peer);
        int seat = SeatOf(peer);
        if (seat >= 0)
        {
            Remove(seat);
        }
    }

    private void OnPacket(int peer, byte[] packet)
    {
        if (!_guard.TryParse(peer, packet, out Message? message))
        {
            if (_guard.IsHopeless(peer))
            {
                Refuse(peer, NetError.ProtocolError);
                OnDisconnected(peer);
            }
            return;
        }
        int seat = SeatOf(peer);
        if (message is HelloMessage hello)
        {
            if (seat < 0)
            {
                Welcome(peer, hello);
            }
            return;
        }
        if (seat < 0)
        {
            return;
        }
        switch (message)
        {
            case SeatChangeMessage change:
                Change(seat, change.Field, change.Value);
                break;
            case RenameMessage rename:
                Rename(seat, rename.Name);
                Publish();
                break;
            case ChatMessagePacket chat:
                PassOnChat(seat, chat.Text);
                break;
            case LeaveMessage:
                Remove(seat);
                break;
        }
    }

    private void Welcome(int peer, HelloMessage hello)
    {
        HashSet<string> maps = [.. hello.Maps.Split('\n')];
        int seat = Array.FindIndex(State.Seats, item => item.Open);
        NetError error =
            hello.Version != Context.Version ? NetError.VersionMismatch
            : hello.Game != Context.Game ? NetError.OtherGame
            : hello.DataHash != Context.Data.ContentHash ? NetError.BalanceMismatch
            : !maps.Contains(HelloMessage.MapKey(Map)) ? NetError.MapMismatch
            : seat < 0 ? NetError.LobbyFull
            : NetError.None;
        if (error != NetError.None)
        {
            Refuse(peer, error);
            return;
        }
        ulong ticket = BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(8)) | 1;
        _clients[seat] = new Client(peer, ticket, maps);
        Occupy(seat, hello.Name);
        _transport.Send(peer, new WelcomeMessage { Seat = seat, Ticket = ticket }.ToPacket());
        AssignStartPositions(Map);
        State.Seats[seat].Ping = _transport.PingOf(peer);
        RulesChanged();
    }

    private void Refuse(int peer, NetError error)
    {
        _transport.Send(peer, new ClosedMessage { Error = error }.ToPacket());
        _transport.Disconnect(peer);
    }

    private void Remove(int seat)
    {
        _clients[seat] = null;
        Vacate(seat, open: true);
        RulesChanged();
    }

    private void Occupy(int seat, string name)
    {
        State.Seats[seat].Open = false;
        State.Seats[seat].Ready = false;
        State.Settings.Seats[seat].Controller = Controller.Human;
        Sides.Join(State.Settings, seat, Context.Data);
        Rename(seat, name);
    }

    private void Vacate(int seat, bool open)
    {
        State.Settings.Seats[seat].Controller = Controller.Empty;
        State.Settings.Seats[seat].Name = "";
        State.Seats[seat].Open = open;
        State.Seats[seat].Ready = false;
        State.Seats[seat].Ping = -1;
    }

    private void Rename(int seat, string name)
    {
        string clean = Message.CleanText(name, Message.MaxNameLength);
        State.Settings.Seats[seat].Name = clean.Length > 0 ? clean : $"Player {seat + 1}";
    }

    private void ChangeAi(int seat, SeatField field, int value)
    {
        if (State.Settings.Seats[seat].Controller >= Controller.AiEasy)
        {
            Change(seat, field, value);
        }
    }

    private void Change(int seat, SeatField field, int value)
    {
        SeatSettings own = State.Settings.Seats[seat];
        switch (field)
        {
            case SeatField.Color when (uint)value < LobbyState.ColorCount:
                TakeUnique(seat, value, other => other.Color, (other, color) => other.Color = color);
                break;
            case SeatField.StartPosition when (uint)value < (uint)Map.MaxPlayers:
                TakeUnique(seat, value, other => other.StartPosition, (other, position) => other.StartPosition = position);
                break;
            case SeatField.Faction when (uint)value < (uint)Context.Data.Factions.Count:
                own.Faction = value;
                break;
            case SeatField.Team when (uint)value < LobbyState.TeamCount:
                own.Team = value;
                break;
            case SeatField.Ready when State.IsHuman(seat):
                State.Seats[seat].Ready = value != 0;
                Publish();
                return;
            default:
                return;
        }
        State.Seats[seat].Ready = false;
        Publish();
    }

    /// <summary>Gives a seat a value that no two seats may share. The seat that had it gets the old one.</summary>
    private void TakeUnique(int seat, int value, Func<SeatSettings, int> get, Action<SeatSettings, int> set)
    {
        SeatSettings own = State.Settings.Seats[seat];
        for (int other = 0; other < State.Seats.Length; other++)
        {
            if (other != seat && get(State.Settings.Seats[other]) == value)
            {
                set(State.Settings.Seats[other], get(own));
                State.Seats[other].Ready = false;
            }
        }
        set(own, value);
    }

    /// <summary>Moves players from places that the map does not have.</summary>
    private void AssignStartPositions(MapData map)
    {
        foreach (SeatSettings seat in State.Settings.Seats)
        {
            if (seat.Controller != Controller.Empty && seat.StartPosition >= map.MaxPlayers)
            {
                SeatSettings unused = State.Settings.Seats.First(other =>
                    other.Controller == Controller.Empty && other.StartPosition < map.MaxPlayers);
                (seat.StartPosition, unused.StartPosition) = (unused.StartPosition, seat.StartPosition);
            }
        }
    }

    /// <summary>Everyone has to agree again when the conditions of the match change.</summary>
    private void RulesChanged()
    {
        foreach (LobbySeat seat in State.Seats)
        {
            seat.Ready = false;
        }
        Publish();
    }

    /// <summary>Starts or stops the countdown and shows the state to everyone.</summary>
    private void Publish()
    {
        Sides.Arrange(State.Settings, Map, Context.Data);
        if (StartProblem != StartProblem.None)
        {
            State.CountdownMilliseconds = -1;
        }
        else if (State.CountdownMilliseconds < 0)
        {
            _countdown = CountdownLength;
            State.CountdownMilliseconds = (int)(CountdownLength * 1000);
        }
        byte[] packet = new LobbyUpdateMessage { State = State }.ToPacket();
        SendToAll(packet);
        RaiseChanged();
    }

    private void PassOnChat(int seat, string text)
    {
        string clean = Message.CleanText(text, Message.MaxChatLength);
        if (clean.Length > 0)
        {
            SendToAll(new ChatMessagePacket { Seat = seat, Text = clean }.ToPacket());
            RaiseChat(seat, clean);
        }
    }

    private void SendToAll(byte[] packet)
    {
        foreach (Client? client in _clients)
        {
            if (client is not null)
            {
                _transport.Send(client.Peer, packet);
            }
        }
    }

    private int SeatOf(int peer) => Array.FindIndex(_clients, client => client?.Peer == peer);
    private IEnumerable<int> Humans() => Enumerable.Range(0, State.Seats.Length).Where(State.IsHuman);
    private bool IsUsed(int seat) => State.Seats[seat].Open || State.Settings.Seats[seat].Controller != Controller.Empty;
    private int UsedSeats() => Enumerable.Range(0, State.Seats.Length).Count(IsUsed);
}
