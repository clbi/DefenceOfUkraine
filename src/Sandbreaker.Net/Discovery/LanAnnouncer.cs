using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace Sandbreaker.Net;

/// <summary>Answers players who search the local network for a lobby.</summary>
public sealed class LanAnnouncer : IDisposable
{
    private const int MaxPacketsPerUpdate = 50;

    private readonly ulong _id = BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(8));
    private readonly int _gamePort;
    private readonly byte[] _buffer = new byte[LanProtocol.MaxPacket];
    private Socket? _socket;

    /// <param name="gamePort">The port of the transport that players should connect to.</param>
    public LanAnnouncer(int gamePort, int searchPort = LanProtocol.DefaultPort)
    {
        _gamePort = gamePort;
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            // Several games on the same computer may listen at once.
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            socket.Bind(new IPEndPoint(IPAddress.Any, searchPort));
            socket.Blocking = false;
            _socket = socket;
        }
        catch (SocketException)
        {
            // Friends can still join with the IP address.
            socket.Dispose();
        }
    }

    /// <summary>False when the search port is taken, so that the lobby cannot be found by itself.</summary>
    public bool IsVisible => _socket is not null;

    /// <summary>Call every frame.</summary>
    public void Update(LanGame game)
    {
        EndPoint sender = new IPEndPoint(IPAddress.Any, 0);
        for (int i = 0; i < MaxPacketsPerUpdate && _socket is { } socket && socket.Available > 0; i++)
        {
            try
            {
                int length = socket.ReceiveFrom(_buffer, ref sender);
                if (LanProtocol.IsQuery(_buffer.AsSpan(0, length)))
                {
                    socket.SendTo(LanProtocol.Reply(_id, _gamePort, game), sender);
                }
            }
            catch (SocketException)
            {
                // The sender has already gone, or sent something too long.
            }
        }
    }

    public void Dispose()
    {
        _socket?.Dispose();
        _socket = null;
    }
}
