using System.Diagnostics;
using System.Text;

namespace Sandbreaker.Net;

public enum RelayState
{
    Connecting,
    /// <summary>Friends can join with <see cref="RelayHost.Code"/>.</summary>
    Open,
    /// <summary>The server does not answer or has no room. The game keeps trying.</summary>
    Unavailable,
    /// <summary>Whoever runs the server closed the room. It does not come back.</summary>
    Closed,
}

/// <summary>
/// Hosts a match through the relay server, so that nobody has to open a port. When the connection
/// to the server breaks it takes the same room back. The players are gone until they return by
/// themselves, exactly as if their own connections had broken.
/// </summary>
/// <param name="server">For example wss://relay.example.com.</param>
public sealed class RelayHost(Uri server) : ITransport
{
    private const int FirstPeer = ITransport.HostPeer + 1;
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan ShortestRetry = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan LongestRetry = TimeSpan.FromSeconds(15);

    private readonly Dictionary<int, Guest> _guests = [];
    private RelaySocket? _socket;
    private string _secret = "";
    private long _lastPing;
    private long _closedAt;
    private TimeSpan _retry = TimeSpan.Zero;
    private bool _disposed;

    /// <summary>The match played with guests from here, until the server knows how it ended.</summary>
    private MatchReport? _match;

    private sealed class Guest
    {
        public int Ping = -1;
    }

    public RelayState State { get; private set; }

    /// <summary>What friends type to join. Empty until the server has answered for the first time.</summary>
    public string Code { get; private set; } = "";
    public bool IsHost => true;

    public event Action<int>? PeerConnected;
    public event Action<int>? PeerDisconnected;
    public event Action<int, byte[]>? PacketReceived;

    public int PingOf(int peer) => _guests.TryGetValue(peer, out Guest? guest) ? guest.Ping : -1;

    public void Send(int peer, byte[] packet)
    {
        if (_guests.ContainsKey(peer))
        {
            SendTo(peer, RelayProtocol.Wrap(packet));
        }
    }

    public void Disconnect(int peer)
    {
        if (_guests.Remove(peer))
        {
            _socket?.Send(RelayProtocol.Frame(RelayProtocol.Leave, peer - FirstPeer, []));
        }
    }

    /// <summary>Only matches that somebody plays through the server are reported.</summary>
    public void Report(MatchReport report)
    {
        bool starts = report.End.Length == 0;
        if (starts ? _guests.Count == 0 : _match is null)
        {
            return;
        }
        _match = report;
        SendReport();
    }

    public void Poll()
    {
        if (_disposed || State == RelayState.Closed)
        {
            return;
        }
        if (_socket is null)
        {
            if (Stopwatch.GetElapsedTime(_closedAt) < _retry)
            {
                return;
            }
            string room = Code.Length > 0 ? $"?code={Code}&secret={Uri.EscapeDataString(_secret)}" : "";
            _socket = new RelaySocket(new Uri(server, $"/v1/host{room}"));
        }
        while (!_disposed && _socket.TryRead(out byte[] message))
        {
            if (State == RelayState.Open)
            {
                Handle(message);
            }
            else
            {
                Greet(message);
            }
        }
        if (_disposed)
        {
            return;
        }
        if (_socket.IsFinished)
        {
            Lose(_socket.CloseCode);
        }
        else if (Stopwatch.GetElapsedTime(_lastPing) >= PingInterval)
        {
            _lastPing = Stopwatch.GetTimestamp();
            foreach (int peer in _guests.Keys)
            {
                SendTo(peer, RelayProtocol.NewPing());
            }
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _guests.Clear();
        _socket?.Close();
    }

    private void SendTo(int peer, byte[] data) =>
        _socket?.Send(RelayProtocol.Frame(RelayProtocol.Data, peer - FirstPeer, data));

    private void SendReport()
    {
        if (_match is null || State != RelayState.Open || _socket is null)
        {
            return;
        }
        _socket.Send(RelayProtocol.Frame(RelayProtocol.Match, 0, _match.ToBytes()));
        if (_match.End.Length > 0)
        {
            _match = null;
        }
    }

    private void Greet(byte[] message)
    {
        string[] parts = Encoding.UTF8.GetString(message).Split(' ');
        if (parts.Length != 2 || !RoomCode.TryParse(parts[0], out string code))
        {
            // Something else than a relay answers at the address.
            _socket!.Close();
            return;
        }
        Code = code;
        _secret = parts[1];
        _retry = TimeSpan.Zero;
        State = RelayState.Open;
        // A server that has restarted knows nothing about the match.
        SendReport();
    }

    private void Handle(byte[] message)
    {
        if (!RelayProtocol.TryReadFrame(message, out byte kind, out int number, out byte[] data))
        {
            return;
        }
        int peer = number + FirstPeer;
        switch (kind)
        {
            case RelayProtocol.Join:
                _guests[peer] = new Guest();
                PeerConnected?.Invoke(peer);
                break;
            case RelayProtocol.Leave:
                if (_guests.Remove(peer))
                {
                    PeerDisconnected?.Invoke(peer);
                }
                break;
            case RelayProtocol.Data when _guests.TryGetValue(peer, out Guest? guest):
                if (RelayProtocol.Unwrap(data, answer => SendTo(peer, answer), ref guest.Ping) is { } packet)
                {
                    PacketReceived?.Invoke(peer, packet);
                }
                break;
        }
    }

    private void Lose(int closeCode)
    {
        _socket = null;
        State = closeCode == RelayProtocol.ClosedByAdmin ? RelayState.Closed : RelayState.Unavailable;
        _closedAt = Stopwatch.GetTimestamp();
        _retry = _retry == TimeSpan.Zero ? ShortestRetry : TimeSpan.FromTicks(Math.Min(_retry.Ticks * 2, LongestRetry.Ticks));
        if (closeCode == RelayProtocol.NoRoom)
        {
            // Somebody else has the code by now. Ask for a new one.
            Code = "";
        }
        int[] lost = [.. _guests.Keys];
        _guests.Clear();
        foreach (int peer in lost)
        {
            PeerDisconnected?.Invoke(peer);
        }
    }
}
