using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Threading.Channels;

namespace Sandbreaker.Net;

/// <summary>
/// One connection to the relay server. The network runs in the background; the game reads what
/// has arrived when it wants to, without waiting.
/// </summary>
internal sealed class RelaySocket
{
    private const int LargestMessage = 8 * 1024 * 1024;
    private static readonly TimeSpan ConnectLimit = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan CloseLimit = TimeSpan.FromSeconds(3);

    /// <summary>How long closing may hold up the game, so that the last packets get away.</summary>
    private static readonly TimeSpan Linger = TimeSpan.FromMilliseconds(200);

    private readonly ConcurrentQueue<byte[]> _received = [];
    private readonly Channel<byte[]> _toSend = Channel.CreateUnbounded<byte[]>(new() { SingleReader = true });
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _sending;
    private volatile bool _closed;

    public RelaySocket(Uri address)
    {
        var socket = new ClientWebSocket();
        // Notices a connection that has died without a word, on both sides of the server.
        socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(4);
        socket.Options.KeepAliveTimeout = TimeSpan.FromSeconds(8);
        Task connecting = Task.Run(() => ConnectAsync(socket, address));
        _sending = Task.Run(() => SendAsync(socket, connecting));
        Task receiving = Task.Run(() => ReceiveAsync(socket, connecting));
        Task.WhenAll(_sending, receiving).ContinueWith(_ => socket.Dispose(), TaskScheduler.Default);
    }

    /// <summary>The reason the server gave for closing, or 0 for a connection that broke or never came about.</summary>
    public int CloseCode { get; private set; }

    /// <summary>The next message, or false when there is none right now.</summary>
    public bool TryRead(out byte[] message) => _received.TryDequeue(out message!);

    /// <summary>True when the connection is gone and everything that arrived has been read.</summary>
    public bool IsFinished => _closed && _received.IsEmpty;

    public void Send(byte[] message) => _toSend.Writer.TryWrite(message);

    /// <summary>Says goodbye after everything already sent.</summary>
    public void Close()
    {
        if (_toSend.Writer.TryComplete())
        {
            _stop.CancelAfter(CloseLimit);
            _sending.Wait(Linger);
        }
    }

    private async Task ConnectAsync(ClientWebSocket socket, Uri address)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        limit.CancelAfter(ConnectLimit);
        await socket.ConnectAsync(address, limit.Token);
    }

    private async Task SendAsync(ClientWebSocket socket, Task connecting)
    {
        try
        {
            await connecting;
            await foreach (byte[] message in _toSend.Reader.ReadAllAsync(_stop.Token))
            {
                await socket.SendAsync(message, WebSocketMessageType.Binary, endOfMessage: true, _stop.Token);
            }
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, _stop.Token);
        }
        catch (Exception error) when (IsExpected(error))
        {
            // The receiving side reports it.
        }
    }

    private async Task ReceiveAsync(ClientWebSocket socket, Task connecting)
    {
        byte[] buffer = new byte[16 * 1024];
        using var message = new MemoryStream();
        try
        {
            await connecting;
            while (true)
            {
                ValueWebSocketReceiveResult part = await socket.ReceiveAsync(buffer.AsMemory(), _stop.Token);
                if (part.MessageType == WebSocketMessageType.Close)
                {
                    CloseCode = (int)(socket.CloseStatus ?? 0);
                    break;
                }
                message.Write(buffer, 0, part.Count);
                if (message.Length > LargestMessage)
                {
                    break;
                }
                if (part.EndOfMessage)
                {
                    _received.Enqueue(message.ToArray());
                    message.SetLength(0);
                }
            }
        }
        catch (Exception error) when (IsExpected(error))
        {
            // Closed without a reason.
        }
        _closed = true;
        // Lets the sending side finish: it answers a goodbye from the server with its own.
        _toSend.Writer.TryComplete();
        _stop.CancelAfter(CloseLimit);
    }

    private static bool IsExpected(Exception error) => error
        is WebSocketException or OperationCanceledException or IOException or HttpRequestException
        or InvalidOperationException or System.Net.Sockets.SocketException;
}
