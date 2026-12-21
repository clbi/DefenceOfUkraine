namespace Sandbreaker.Net;

/// <summary>
/// Moves packets between the host and the clients. ENet is the first implementation; a relay or
/// Steam can be added later without touching anything above this interface.
/// The host has peer id 1. Clients can only talk to the host. A client that cannot connect gets
/// PeerDisconnected for the host. Disposing sends what is waiting and closes every connection.
/// </summary>
public interface ITransport : IDisposable
{
    public const int HostPeer = 1;

    bool IsHost { get; }

    event Action<int>? PeerConnected;
    event Action<int>? PeerDisconnected;
    event Action<int, byte[]>? PacketReceived;

    /// <summary>Sends a reliable packet. Packets to one peer arrive in order.</summary>
    void Send(int peer, byte[] packet);

    /// <summary>
    /// Closes the connection to a peer after everything already sent has been delivered.
    /// PeerDisconnected is not raised for it.
    /// </summary>
    void Disconnect(int peer);

    /// <summary>Round trip time in milliseconds, or -1 when unknown.</summary>
    int PingOf(int peer);

    /// <summary>Delivers waiting events. Call every frame.</summary>
    void Poll();
}
