namespace Sandbreaker.Net;

/// <summary>The lobby on a computer that joins somebody else. Also the way back into a running match.</summary>
public sealed class ClientLobby : Lobby
{
    private const double JoinTimeout = 10;

    private readonly Func<ITransport> _connect;
    private readonly ITransport _transport;
    private readonly string _playerName;
    private double _waited;
    private bool _joined;

    /// <param name="connect">Starts a new connection to the host. Used again if the connection breaks during the match.</param>
    /// <param name="ticket">The <see cref="Ticket"/> from before a crash, to return to a running match, or 0.</param>
    public ClientLobby(GameContext context, Func<ITransport> connect, string playerName, ulong ticket = 0) : base(context)
    {
        _connect = connect;
        _playerName = playerName;
        Ticket = ticket;
        _transport = connect();
        _transport.PeerConnected += OnConnected;
        _transport.PeerDisconnected += OnDisconnected;
        _transport.PacketReceived += OnPacket;
    }

    public override bool IsHost => false;

    /// <summary>
    /// Proves who this player is. Whoever has it can return to the seat for as long as the match
    /// waits. Zero until the host has let the player in.
    /// </summary>
    public ulong Ticket { get; private set; }

    public override void SetName(string name) => Send(new RenameMessage { Name = name });
    public override void SendChat(string text) => Send(new ChatMessagePacket { Text = Message.CleanText(text, Message.MaxChatLength) });
    internal override void RequestChange(SeatField field, int value) => Send(new SeatChangeMessage { Field = field, Value = value });

    protected override void OnUpdate(double deltaSeconds)
    {
        _transport.Poll();
        if (IsOver || _joined)
        {
            return;
        }
        _waited += deltaSeconds;
        if (_waited > JoinTimeout)
        {
            Fail(NetError.ConnectionFailed);
        }
    }

    protected override void OnLeave()
    {
        Send(new LeaveMessage());
        _transport.Dispose();
    }

    private void Send(Message message) => _transport.Send(ITransport.HostPeer, message.ToPacket());

    private void Fail(NetError error)
    {
        Unsubscribe();
        _transport.Dispose();
        Close(error);
    }

    private void Unsubscribe()
    {
        _transport.PeerConnected -= OnConnected;
        _transport.PeerDisconnected -= OnDisconnected;
        _transport.PacketReceived -= OnPacket;
    }

    private void OnConnected(int peer) => Send(HelloMessage.For(Context, _playerName, Ticket, HelloMessage.NoMatch));

    private void OnDisconnected(int peer) => Fail(_joined ? NetError.ConnectionLost : NetError.ConnectionFailed);

    private void OnPacket(int peer, byte[] packet)
    {
        if (IsOver)
        {
            return;
        }
        try
        {
            Handle(Message.Parse(packet));
        }
        catch (InvalidDataException)
        {
            Fail(NetError.ProtocolError);
        }
    }

    private void Handle(Message message)
    {
        switch (message)
        {
            case WelcomeMessage welcome:
                LocalSeat = welcome.Seat;
                Ticket = welcome.Ticket;
                _joined = true;
                break;
            case ClosedMessage closed:
                Fail(closed.Error);
                break;
            case LobbyUpdateMessage update:
                State = update.State;
                RaiseChanged();
                break;
            case ChatMessagePacket chat:
                RaiseChat(chat.Seat, chat.Text);
                break;
            case StartMessage start:
                EnterMatch(ClientSession.Begin(Context, start.Settings, LocalSeat, Ticket, _transport, _connect));
                break;
            case RejoinMessage rejoin:
                LocalSeat = rejoin.Seat;
                EnterMatch(ClientSession.Resume(Context, rejoin, Ticket, _transport, _connect));
                break;
        }
    }

    private void EnterMatch(ClientSession session)
    {
        Unsubscribe();
        BeginMatch(session);
    }
}
