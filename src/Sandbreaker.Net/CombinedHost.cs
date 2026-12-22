namespace Sandbreaker.Net;

/// <summary>
/// Listens in several ways at once, so that players on the local network and players elsewhere can
/// meet in the same match.
/// </summary>
public sealed class CombinedHost : ITransport
{
    private readonly ITransport[] _parts;
    private readonly Dictionary<int, (ITransport Part, int Peer)> _peers = [];
    private readonly Dictionary<(ITransport Part, int Peer), int> _ids = [];
    private int _nextId = ITransport.HostPeer + 1;

    /// <param name="parts">Listening transports. This one owns them.</param>
    public CombinedHost(params ITransport[] parts)
    {
        _parts = parts;
        foreach (ITransport part in parts)
        {
            part.PeerConnected += peer =>
            {
                int id = _nextId++;
                _ids[(part, peer)] = id;
                _peers[id] = (part, peer);
                PeerConnected?.Invoke(id);
            };
            part.PeerDisconnected += peer =>
            {
                if (_ids.TryGetValue((part, peer), out int id))
                {
                    Forget(id);
                    PeerDisconnected?.Invoke(id);
                }
            };
            part.PacketReceived += (peer, packet) =>
            {
                if (_ids.TryGetValue((part, peer), out int id))
                {
                    PacketReceived?.Invoke(id, packet);
                }
            };
        }
    }

    public bool IsHost => true;
    public event Action<int>? PeerConnected;
    public event Action<int>? PeerDisconnected;
    public event Action<int, byte[]>? PacketReceived;

    public void Send(int peer, byte[] packet)
    {
        if (_peers.TryGetValue(peer, out var target))
        {
            target.Part.Send(target.Peer, packet);
        }
    }

    public void Disconnect(int peer)
    {
        if (_peers.TryGetValue(peer, out var target))
        {
            Forget(peer);
            target.Part.Disconnect(target.Peer);
        }
    }

    public void Report(MatchReport report)
    {
        foreach (ITransport part in _parts)
        {
            part.Report(report);
        }
    }

    public int PingOf(int peer) => _peers.TryGetValue(peer, out var target) ? target.Part.PingOf(target.Peer) : -1;

    public void Poll()
    {
        foreach (ITransport part in _parts)
        {
            part.Poll();
        }
    }

    public void Dispose()
    {
        foreach (ITransport part in _parts)
        {
            part.Dispose();
        }
    }

    private void Forget(int id)
    {
        _ids.Remove(_peers[id]);
        _peers.Remove(id);
    }
}
