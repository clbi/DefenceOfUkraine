namespace Sandbreaker.Net.Tests;

/// <summary>
/// A network in memory with its own clock, so that minutes of play take a moment and every run is
/// the same. Lost packets are sent again after a while, as ENet does, and hold up those behind them.
/// </summary>
internal sealed class SimulatedNetwork(int seed = 1)
{
    private readonly Random _random = new(seed);
    private readonly List<Link> _links = [];
    private int _nextPeer = 2;

    /// <summary>Seconds one way.</summary>
    public double Delay { get; set; } = 0.001;
    public double Jitter { get; set; }
    public double Loss { get; set; }
    public double Now { get; private set; }
    public HostTransport Host { get; private set; } = null!;

    /// <summary>False while the host cannot be reached by new connections.</summary>
    public bool Reachable { get; set; } = true;

    public void Advance(double seconds) => Now += seconds;

    public HostTransport Listen() => Host = new HostTransport(this);

    public ClientTransport Connect()
    {
        var link = new Link(this, _nextPeer++);
        link.Client = new ClientTransport(link);
        if (Reachable)
        {
            _links.Add(link);
            link.ToHost.Push(null);
            link.ToClient.Push(null);
        }
        return link.Client;
    }

    /// <summary>Pulls the cable of a client. Nobody is told; everything on the way is lost.</summary>
    public void Cut(ClientTransport client) => client.Link.IsCut = true;

    private double Arrival()
    {
        double arrival = Now + Delay + _random.NextDouble() * Jitter;
        for (double retry = Delay * 2 + 0.03; _random.NextDouble() < Loss; retry *= 2)
        {
            arrival += retry;
        }
        return arrival;
    }

    /// <summary>One direction of a connection. The first packet, null, stands for the connection itself.</summary>
    internal sealed class Pipe(SimulatedNetwork network)
    {
        private readonly Queue<(double Arrival, byte[]? Packet)> _packets = [];
        private double _latest;

        public void Push(byte[]? packet)
        {
            _latest = Math.Max(_latest, network.Arrival());
            _packets.Enqueue((_latest, packet));
        }

        public bool TryTake(out byte[]? packet)
        {
            packet = null;
            if (!_packets.TryPeek(out var next) || next.Arrival > network.Now)
            {
                return false;
            }
            packet = _packets.Dequeue().Packet;
            return true;
        }

        public bool IsEmpty => _packets.Count == 0;
    }

    internal sealed class Link(SimulatedNetwork network, int peer)
    {
        public int Peer => peer;
        public SimulatedNetwork Network => network;
        public Pipe ToHost { get; } = new(network);
        public Pipe ToClient { get; } = new(network);
        public ClientTransport Client { get; set; } = null!;
        public bool IsCut;
        public bool ClosedByHost;
        public bool ClosedByClient;
    }

    internal sealed class HostTransport(SimulatedNetwork network) : ITransport
    {
        public bool IsDisposed { get; private set; }
        public bool IsHost => true;
        public event Action<int>? PeerConnected;
        public event Action<int>? PeerDisconnected;
        public event Action<int, byte[]>? PacketReceived;

        public void Send(int peer, byte[] packet)
        {
            if (network._links.Find(link => link.Peer == peer) is { IsCut: false, ClosedByHost: false } link)
            {
                link.ToClient.Push(packet);
            }
        }

        public void Disconnect(int peer)
        {
            if (network._links.Find(link => link.Peer == peer) is { } link)
            {
                link.ClosedByHost = true;
            }
        }

        public int PingOf(int peer) => (int)(network.Delay * 2000);

        public void Poll()
        {
            foreach (Link link in network._links.ToList())
            {
                while (!link.IsCut && !link.ClosedByHost && link.ToHost.TryTake(out byte[]? packet))
                {
                    if (packet is null)
                    {
                        PeerConnected?.Invoke(link.Peer);
                    }
                    else
                    {
                        PacketReceived?.Invoke(link.Peer, packet);
                    }
                }
                if (link.ClosedByClient && link.ToHost.IsEmpty && !link.ClosedByHost && !link.IsCut)
                {
                    link.ClosedByHost = true;
                    PeerDisconnected?.Invoke(link.Peer);
                }
            }
        }

        public void Dispose()
        {
            IsDisposed = true;
            foreach (Link link in network._links)
            {
                link.ClosedByHost = true;
            }
        }
    }

    internal sealed class ClientTransport(Link link) : ITransport
    {
        private bool _closed;
        public Link Link => link;
        public bool IsHost => false;
        public event Action<int>? PeerConnected;
        public event Action<int>? PeerDisconnected;
        public event Action<int, byte[]>? PacketReceived;

        public void Send(int peer, byte[] packet)
        {
            if (!link.IsCut && !_closed)
            {
                link.ToHost.Push(packet);
            }
        }

        public void Disconnect(int peer) => Dispose();
        public int PingOf(int peer) => (int)(link.Network.Delay * 2000);

        public void Poll()
        {
            while (!link.IsCut && !_closed && link.ToClient.TryTake(out byte[]? packet))
            {
                if (packet is null)
                {
                    PeerConnected?.Invoke(ITransport.HostPeer);
                }
                else
                {
                    PacketReceived?.Invoke(ITransport.HostPeer, packet);
                }
            }
            if (!_closed && !link.IsCut && link.ClosedByHost && link.ToClient.IsEmpty)
            {
                _closed = true;
                PeerDisconnected?.Invoke(ITransport.HostPeer);
            }
        }

        public void Dispose()
        {
            _closed = true;
            link.ClosedByClient = true;
        }
    }
}
