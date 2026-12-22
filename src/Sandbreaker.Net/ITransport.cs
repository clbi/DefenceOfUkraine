namespace Sandbreaker.Net;

/// <summary>
/// Moves packets between the host and the clients. ENet connects directly and
/// the relay classes through a server; nothing above this interface knows the difference.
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

    /// <summary>Why a client that was refused or cut off lost its host.</summary>
    NetError Failure => NetError.ConnectionFailed;

    /// <summary>Sends a reliable packet. Packets to one peer arrive in order.</summary>
    void Send(int peer, byte[] packet);

    /// <summary>
    /// Closes the connection to a peer after everything already sent has been delivered.
    /// PeerDisconnected is not raised for it.
    /// </summary>
    void Disconnect(int peer);

    /// <summary>Round trip time in milliseconds, or -1 when unknown.</summary>
    int PingOf(int peer);

    /// <summary>Tells a server in between, if there is one, about the match. Only on the host.</summary>
    void Report(MatchReport report)
    {
    }

    /// <summary>Delivers waiting events. Call every frame.</summary>
    void Poll();
}
