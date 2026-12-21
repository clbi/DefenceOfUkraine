using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Sandbreaker.Net;

/// <summary>Searches the local network for lobbies for as long as it is updated.</summary>
public sealed class LanBrowser : IDisposable
{
    private const double SearchInterval = 1;
    private const double ForgetAfter = 3.5;
    private const int MaxPacketsPerUpdate = 50;

    private readonly string _version;
    private readonly int _searchPort;
    private readonly Socket _socket;
    private readonly byte[] _buffer = new byte[LanProtocol.MaxPacket];
    private readonly Dictionary<ulong, Entry> _entries = [];
    private double _untilSearch;

    private sealed record Entry(FoundGame Game)
    {
        public double Age;
    }

    public LanBrowser(GameContext context, int searchPort = LanProtocol.DefaultPort)
    {
        _version = context.Version;
        _searchPort = searchPort;
        _socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)
        {
            Blocking = false,
            EnableBroadcast = true,
        };
        _socket.Bind(new IPEndPoint(IPAddress.Any, 0));
    }

    /// <summary>Lobbies that have answered lately, sorted by host name.</summary>
    public IReadOnlyList<FoundGame> Games { get; private set; } = [];
    public event Action? Changed;

    /// <summary>Call every frame.</summary>
    public void Update(double deltaSeconds)
    {
        _untilSearch -= deltaSeconds;
        if (_untilSearch <= 0)
        {
            _untilSearch = SearchInterval;
            Search();
        }
        foreach (Entry entry in _entries.Values)
        {
            entry.Age += deltaSeconds;
        }
        Receive();
        foreach (ulong id in _entries.Where(pair => pair.Value.Age > ForgetAfter).Select(pair => pair.Key).ToList())
        {
            _entries.Remove(id);
        }
        List<FoundGame> games =
        [
            .. _entries.Values.Select(entry => entry.Game)
                .OrderBy(game => game.Game.HostName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(game => game.Address, StringComparer.Ordinal).ThenBy(game => game.Port),
        ];
        if (!games.SequenceEqual(Games))
        {
            Games = games;
            Changed?.Invoke();
        }
    }

    public void Dispose() => _socket.Dispose();

    private void Search()
    {
        foreach (IPAddress address in SearchAddresses())
        {
            try
            {
                _socket.SendTo(LanProtocol.Query, new IPEndPoint(address, _searchPort));
            }
            catch (SocketException)
            {
                // This network card is not connected to anything.
            }
        }
    }

    private void Receive()
    {
        EndPoint sender = new IPEndPoint(IPAddress.Any, 0);
        for (int i = 0; i < MaxPacketsPerUpdate && _socket.Available > 0; i++)
        {
            try
            {
                int length = _socket.ReceiveFrom(_buffer, ref sender);
                if (LanProtocol.TryReadReply(_buffer[..length], out ulong id, out int port, out LanGame game))
                {
                    string address = ((IPEndPoint)sender).Address.ToString();
                    // A host that answers on several addresses keeps the first one.
                    if (_entries.TryGetValue(id, out Entry? known) && known.Game.Address != address && known.Age < ForgetAfter)
                    {
                        continue;
                    }
                    _entries[id] = new Entry(new FoundGame(address, port, game, game.Version == _version));
                }
            }
            catch (SocketException)
            {
                // Nobody listens at one of the addresses.
            }
        }
    }

    /// <summary>
    /// The broadcast address of every network card. The general one, 255.255.255.255, only leaves
    /// through one card, which is often a virtual one. This computer is included for testing.
    /// </summary>
    private static List<IPAddress> SearchAddresses()
    {
        var addresses = new List<IPAddress> { IPAddress.Loopback, IPAddress.Broadcast };
        try
        {
            foreach (NetworkInterface card in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (card.OperationalStatus != OperationalStatus.Up || card.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }
                foreach (UnicastIPAddressInformation info in card.GetIPProperties().UnicastAddresses)
                {
                    if (info.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        byte[] address = info.Address.GetAddressBytes();
                        byte[] mask = info.IPv4Mask.GetAddressBytes();
                        addresses.Add(new IPAddress([.. address.Zip(mask, (a, m) => (byte)(a | ~m))]));
                    }
                }
            }
        }
        catch (NetworkInformationException)
        {
            // The general address has to do.
        }
        return addresses;
    }
}
