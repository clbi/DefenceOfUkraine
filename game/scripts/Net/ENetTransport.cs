using Godot;
using Sandbreaker.Net;

namespace Sandbreaker.Game.Net;

/// <summary>Connects the host and the clients directly with ENet, over a local network or an IP address.</summary>
public sealed class ENetTransport : ITransport
{
    public const int DefaultPort = 47624;

    private const int MaxPeers = 16;
    private const int Channel = 0;

    /// <summary>How long closing may take, so that the last packets arrive.</summary>
    private const int LingerMilliseconds = 150;

    // A connection is given up when packets stay unanswered for this long, in milliseconds.
    private const int TimeoutLimit = 32;
    private const int TimeoutMinimum = 4000;
    private const int TimeoutMaximum = 8000;

    private readonly ENetConnection _connection = new();
    private readonly Dictionary<ulong, int> _idByPeer = [];
    private readonly Dictionary<int, ENetPacketPeer> _peers = [];
    private int _nextId = ITransport.HostPeer + 1;
    private bool _disposed;

    /// <summary>Set when a client could not even start to connect. Reported by the next poll.</summary>
    private bool _failed;

    private ENetTransport(bool isHost) => IsHost = isHost;

    public bool IsHost { get; }

    public event Action<int>? PeerConnected;
    public event Action<int>? PeerDisconnected;
    public event Action<int, byte[]>? PacketReceived;

    /// <summary>Listens for players, or returns null when the port is taken.</summary>
    public static ENetTransport? Host(int port = DefaultPort)
    {
        var transport = new ENetTransport(isHost: true);
        if (transport._connection.CreateHostBound("*", port, MaxPeers, 1) != Error.Ok)
        {
            transport._disposed = true;
            transport._connection.Dispose();
            return null;
        }
        return transport;
    }

    /// <summary>Connects to a host. An address that cannot be reached gives PeerDisconnected.</summary>
    public static ENetTransport Join(string address, int port = DefaultPort)
    {
        var transport = new ENetTransport(isHost: false);
        ENetPacketPeer? peer = transport._connection.CreateHost(1, 1) == Error.Ok
            ? transport._connection.ConnectToHost(address, port, 1)
            : null;
        if (peer is null)
        {
            transport._failed = true;
        }
        else
        {
            transport.Add(peer, ITransport.HostPeer);
        }
        return transport;
    }

    public void Send(int peer, byte[] packet)
    {
        if (!_disposed && _peers.TryGetValue(peer, out ENetPacketPeer? target)
            && target.GetState() == ENetPacketPeer.PeerState.Connected)
        {
            target.Send(Channel, packet, (int)ENetPacketPeer.FlagReliable);
        }
    }

    public void Disconnect(int peer)
    {
        if (!_disposed && Remove(peer) is { } target)
        {
            target.PeerDisconnectLater();
        }
    }

    public int PingOf(int peer) => _peers.TryGetValue(peer, out ENetPacketPeer? target)
        ? (int)target.GetStatistic(ENetPacketPeer.PeerStatistic.RoundTripTime)
        : -1;

    public void Poll()
    {
        if (_failed)
        {
            _failed = false;
            PeerDisconnected?.Invoke(ITransport.HostPeer);
        }
        // A handler may dispose of this transport.
        while (!_disposed)
        {
            using Godot.Collections.Array result = _connection.Service();
            var type = (ENetConnection.EventType)result[0].AsInt32();
            if (type is ENetConnection.EventType.None or ENetConnection.EventType.Error)
            {
                break;
            }
            var peer = (ENetPacketPeer)result[1].AsGodotObject();
            bool known = _idByPeer.TryGetValue(peer.GetInstanceId(), out int id);
            switch (type)
            {
                case ENetConnection.EventType.Connect:
                    id = known ? id : Add(peer, _nextId++);
                    peer.SetTimeout(TimeoutLimit, TimeoutMinimum, TimeoutMaximum);
                    PeerConnected?.Invoke(id);
                    break;
                case ENetConnection.EventType.Disconnect when known:
                    Remove(id);
                    PeerDisconnected?.Invoke(id);
                    break;
                case ENetConnection.EventType.Receive:
                    byte[] packet = peer.GetPacket();
                    if (known)
                    {
                        PacketReceived?.Invoke(id, packet);
                    }
                    break;
            }
        }
        if (!_disposed)
        {
            _connection.Flush();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        if (!_failed)
        {
            Linger();
            _connection.Destroy();
        }
        _peers.Clear();
        _idByPeer.Clear();
        _connection.Dispose();
    }

    private void Linger()
    {
        List<ENetPacketPeer> closing = [];
        foreach (ENetPacketPeer peer in _connection.GetPeers())
        {
            if (peer.GetState() == ENetPacketPeer.PeerState.Connected)
            {
                peer.PeerDisconnectLater();
            }
            if (peer.GetState() == ENetPacketPeer.PeerState.DisconnectLater || peer.GetState() == ENetPacketPeer.PeerState.Disconnecting)
            {
                closing.Add(peer);
            }
        }
        ulong end = Time.GetTicksMsec() + LingerMilliseconds;
        while (closing.Count > 0 && Time.GetTicksMsec() < end)
        {
            using Godot.Collections.Array result = _connection.Service(10);
            closing.RemoveAll(peer => peer.GetState() == ENetPacketPeer.PeerState.Disconnected);
        }
    }

    private int Add(ENetPacketPeer peer, int id)
    {
        _idByPeer[peer.GetInstanceId()] = id;
        _peers[id] = peer;
        return id;
    }

    private ENetPacketPeer? Remove(int id)
    {
        if (_peers.Remove(id, out ENetPacketPeer? peer))
        {
            _idByPeer.Remove(peer.GetInstanceId());
        }
        return peer;
    }
}
