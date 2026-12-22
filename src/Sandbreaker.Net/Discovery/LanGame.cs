using Sandbreaker.Simulation.Core;

namespace Sandbreaker.Net;

/// <summary>What a host tells the local network about its lobby.</summary>
public sealed record LanGame(string HostName, string MapId, int Players, int OpenSeats, string Version, string Game);

/// <summary>A lobby found on the local network. Join it with <see cref="Address"/> and <see cref="Port"/>.</summary>
public sealed record FoundGame(string Address, int Port, LanGame Game, bool VersionMatches);

/// <summary>The packets of the search. They are separate from the match, which uses another port.</summary>
internal static class LanProtocol
{
    /// <summary>UDP port where hosts listen for searches.</summary>
    public const int DefaultPort = 47625;
    public const int MaxPacket = 1024;

    private const ulong QueryMagic = 0x3151_4E41_4C42_5331;
    private const ulong ReplyMagic = 0x3152_4E41_4C42_5331;

    public static byte[] Query { get; } = BuildQuery();

    private static byte[] BuildQuery()
    {
        var writer = new StateWriter();
        ulong magic = QueryMagic;
        writer.ULong(ref magic);
        return writer.ToArray();
    }

    public static bool IsQuery(ReadOnlySpan<byte> packet) => packet.SequenceEqual(Query);

    /// <param name="id">Differs between hosts, and stays the same when one host answers on several addresses.</param>
    public static byte[] Reply(ulong id, int port, LanGame game)
    {
        var writer = new StateWriter();
        Sync(writer, ref id, ref port, ref game);
        return writer.ToArray();
    }

    public static bool TryReadReply(byte[] packet, out ulong id, out int port, out LanGame game)
    {
        id = 0;
        port = 0;
        game = new LanGame("", "", 0, 0, "", "");
        try
        {
            Sync(new StateReader(packet), ref id, ref port, ref game);
            return port is > 0 and <= 65535;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    private static void Sync(StateSync s, ref ulong id, ref int port, ref LanGame game)
    {
        ulong magic = ReplyMagic;
        s.ULong(ref magic);
        if (magic != ReplyMagic)
        {
            throw new InvalidDataException("Not a Sandbreaker packet.");
        }
        (string hostName, string mapId, int players, int openSeats, string version, string kind) = game;
        s.ULong(ref id);
        s.Int(ref port);
        s.String(ref hostName);
        s.String(ref mapId);
        s.Int(ref players);
        s.Int(ref openSeats);
        s.String(ref version);
        s.String(ref kind);
        game = new LanGame(Message.CleanText(hostName, Message.MaxNameLength), mapId, players, openSeats, version, kind);
    }
}
