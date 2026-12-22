using System.Diagnostics;

namespace Sandbreaker.Net;

/// <summary>Joins a match through the relay server with a room code.</summary>
public sealed class RelayGuest(Uri server, string code) : ITransport
{
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(1);

    private readonly RelaySocket _socket = new(new Uri(server, $"/v1/join?code={Uri.EscapeDataString(code)}"));
    private int _ping = -1;
    private long _lastPing;
    private bool _connected;
    private bool _over;

    public bool IsHost => false;
    public NetError Failure { get; private set; } = NetError.ConnectionFailed;

    public event Action<int>? PeerConnected;
    public event Action<int>? PeerDisconnected;
    public event Action<int, byte[]>? PacketReceived;

    public int PingOf(int peer) => _ping;

    public void Send(int peer, byte[] packet)
    {
        if (_connected && !_over)
        {
            _socket.Send(RelayProtocol.Wrap(packet));
        }
    }

    public void Disconnect(int peer) => Dispose();

    public void Poll()
    {
        while (!_over && _socket.TryRead(out byte[] message))
        {
            if (!_connected)
            {
                _connected = true;
                PeerConnected?.Invoke(ITransport.HostPeer);
            }
            else if (RelayProtocol.Unwrap(message, _socket.Send, ref _ping) is { } packet)
            {
                PacketReceived?.Invoke(ITransport.HostPeer, packet);
            }
        }
        if (_over)
        {
            return;
        }
        if (_socket.IsFinished)
        {
            _over = true;
            Failure = _socket.CloseCode switch
            {
                RelayProtocol.NoRoom or RelayProtocol.ClosedByAdmin => NetError.RoomNotFound,
                RelayProtocol.RoomFull => NetError.LobbyFull,
                RelayProtocol.HostAway => NetError.HostAway,
                _ => NetError.RelayUnavailable,
            };
            _socket.Close();
            PeerDisconnected?.Invoke(ITransport.HostPeer);
        }
        else if (_connected && Stopwatch.GetElapsedTime(_lastPing) >= PingInterval)
        {
            _lastPing = Stopwatch.GetTimestamp();
            _socket.Send(RelayProtocol.NewPing());
        }
    }

    public void Dispose()
    {
        _over = true;
        _socket.Close();
    }
}
