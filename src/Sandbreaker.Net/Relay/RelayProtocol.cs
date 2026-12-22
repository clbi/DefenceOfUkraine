using System.Buffers.Binary;
using System.Diagnostics;

namespace Sandbreaker.Net;

/// <summary>
/// What the game and the relay server agree on. server/relay.go describes it. The server passes
/// data on without looking at it, so the first byte of the data is ours: it separates the packets
/// of the match from the pings between the players.
/// </summary>
internal static class RelayProtocol
{
    public const byte Data = 0;
    public const byte Join = 1;
    public const byte Leave = 2;
    public const byte Match = 3;

    public const int NoRoom = 4001;
    public const int RoomFull = 4002;
    public const int Limit = 4003;
    public const int HostAway = 4004;
    public const int ClosedByAdmin = 4005;

    private const int HeaderLength = 3;
    private const byte Packet = 0;
    private const byte Ping = 1;
    private const byte Pong = 2;

    public static byte[] Wrap(byte[] packet) => [Packet, .. packet];

    public static byte[] NewPing()
    {
        byte[] ping = new byte[9];
        ping[0] = Ping;
        BinaryPrimitives.WriteInt64LittleEndian(ping.AsSpan(1), Stopwatch.GetTimestamp());
        return ping;
    }

    public static byte[] Frame(byte kind, int guest, ReadOnlySpan<byte> data)
    {
        byte[] frame = new byte[HeaderLength + data.Length];
        frame[0] = kind;
        BinaryPrimitives.WriteUInt16LittleEndian(frame.AsSpan(1), (ushort)guest);
        data.CopyTo(frame.AsSpan(HeaderLength));
        return frame;
    }

    public static bool TryReadFrame(byte[] message, out byte kind, out int guest, out byte[] data)
    {
        bool valid = message.Length >= HeaderLength;
        kind = valid ? message[0] : (byte)0;
        guest = valid ? BinaryPrimitives.ReadUInt16LittleEndian(message.AsSpan(1)) : 0;
        data = valid ? message[HeaderLength..] : [];
        return valid;
    }

    /// <summary>Returns a packet of the match, or null after taking care of anything else.</summary>
    public static byte[]? Unwrap(byte[] data, Action<byte[]> answer, ref int ping)
    {
        if (data.Length == 0)
        {
            return null;
        }
        switch (data[0])
        {
            case Packet:
                return data[1..];
            case Ping when data.Length == 9:
                answer([Pong, .. data[1..]]);
                return null;
            case Pong when data.Length == 9:
                double sample = Stopwatch.GetElapsedTime(BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(1))).TotalMilliseconds;
                if (sample is >= 0 and < 60_000)
                {
                    ping = ping < 0 ? (int)sample : (int)((ping * 3 + sample) / 4);
                }
                return null;
            default:
                return null;
        }
    }
}
