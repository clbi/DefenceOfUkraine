using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net;

/// <summary>What a list of replays shows about one of them.</summary>
/// <param name="Playable">False when it was saved by another version, or with other balance or map files.</param>
public sealed record ReplayHeader(
    string Version, DateTimeOffset SavedAt, int LengthTicks, int WinningTeam, MatchSettings Settings, string Game, bool Playable)
{
    /// <summary>Playing time at normal speed, with pauses.</summary>
    public TimeSpan Length => TimeSpan.FromSeconds((double)LengthTicks / WorldMath.TicksPerSecond);
}

/// <summary>
/// A saved match: a small header that can be read by itself, then the packed commands.
/// </summary>
public static class ReplayFile
{
    public const string Folder = "replays";
    public const string Extension = ".sbreplay";

    private const int FormatVersion = 2;
    private const int MaxHeaderLength = 64 * 1024;
    private static ReadOnlySpan<byte> Magic => "SBRP"u8;

    private sealed class Content
    {
        public int Format = FormatVersion;
        public string Version = "";
        public string Game = "sandbreaker";
        public string DataHash = "";
        public string MapHash = "";
        public ulong SavedAt;
        public int Offset;
        public int Steps;
        public int WinningTeam = -1;
        public ulong FinalChecksum;
        public MatchSettings Settings = new();

        public void Sync(StateSync s)
        {
            s.Int(ref Format);
            if (Format is < 1 or > FormatVersion)
            {
                throw new InvalidDataException($"Unsupported replay format {Format}.");
            }
            s.String(ref Version);
            // Format 1 is from before there was more than one game.
            if (Format >= 2)
            {
                s.String(ref Game);
            }
            s.String(ref DataHash);
            s.String(ref MapHash);
            s.ULong(ref SavedAt);
            s.Int(ref Offset);
            s.Int(ref Steps);
            s.Int(ref WinningTeam);
            s.ULong(ref FinalChecksum);
            Settings.Sync(s);
        }
    }

    /// <summary>Reads only the beginning. Throws <see cref="InvalidDataException"/> when it is not a replay.</summary>
    public static ReplayHeader ReadHeader(GameContext context, Stream stream) => ToHeader(context, ReadContent(stream));

    /// <summary>
    /// Opens a replay from the start. Throws <see cref="InvalidDataException"/> when the file is
    /// damaged or not <see cref="ReplayHeader.Playable"/>.
    /// </summary>
    public static ReplaySession Open(GameContext context, Stream stream)
    {
        Content content = ReadContent(stream);
        ReplayHeader header = ToHeader(context, content);
        if (!header.Playable)
        {
            throw new InvalidDataException("The replay belongs to another version of the game.");
        }
        using var rest = new MemoryStream();
        stream.CopyTo(rest);
        var reader = new StateReader(Compression.Unpack(rest.ToArray()));
        var frames = new List<Frame>();
        reader.ObjectList(frames, () => new Frame(), (item, sync) => item.Sync(sync));
        var record = MatchRecord.Restore(content.Settings, frames, content.Steps);
        var simulation = new Simulation.Simulation(context.Data, context.FindMap(content.Settings.MapId)!, content.Settings);
        return new ReplaySession(simulation, record, header, content.FinalChecksum);
    }

    /// <summary>Saves the match so far and returns the path, or null when nothing was saved.</summary>
    internal static string? Save(GameContext context, Simulation.Simulation simulation, MatchRecord record)
    {
        // A mission needs its script as well, which a replay does not contain.
        if (record.StepCount == 0 || record.Settings.MissionId.Length > 0)
        {
            return null;
        }
        DateTimeOffset now = context.Now;
        var content = new Content
        {
            Version = context.Version,
            Game = context.Game,
            DataHash = context.Data.ContentHash,
            MapHash = simulation.Map.ContentHash,
            SavedAt = (ulong)now.ToUnixTimeSeconds(),
            Offset = (int)now.Offset.TotalMinutes,
            Steps = record.StepCount,
            WinningTeam = simulation.World.WinningTeam,
            FinalChecksum = simulation.Checksum(),
            Settings = record.Settings,
        };
        var header = new StateWriter();
        content.Sync(header);
        byte[] headerBytes = header.ToArray();
        var body = new StateWriter();
        body.ObjectList(record.Frames, () => new Frame(), (item, sync) => item.Sync(sync));
        return context.Save(Folder, Extension,
            [.. Magic, .. BitConverter.GetBytes(headerBytes.Length), .. headerBytes, .. Compression.Pack(body.ToArray())]);
    }

    private static Content ReadContent(Stream stream)
    {
        byte[] start = ReadBytes(stream, 8);
        int length = BitConverter.ToInt32(start, 4);
        if (!start.AsSpan(0, 4).SequenceEqual(Magic) || length is < 0 or > MaxHeaderLength)
        {
            throw new InvalidDataException("Not a replay file.");
        }
        var content = new Content();
        content.Sync(new StateReader(ReadBytes(stream, length)));
        if (content.Steps < 0 || Math.Abs(content.Offset) > 14 * 60 || content.SavedAt > 253402300799)
        {
            throw new InvalidDataException("The replay header is damaged.");
        }
        return content;
    }

    private static byte[] ReadBytes(Stream stream, int count)
    {
        byte[] data = new byte[count];
        if (stream.ReadAtLeast(data, count, throwOnEndOfStream: false) < count)
        {
            throw new InvalidDataException("The replay file is too short.");
        }
        return data;
    }

    private static ReplayHeader ToHeader(GameContext context, Content content) => new(
        content.Version,
        DateTimeOffset.FromUnixTimeSeconds((long)content.SavedAt).ToOffset(TimeSpan.FromMinutes(content.Offset)),
        content.Steps,
        content.WinningTeam,
        content.Settings,
        content.Game,
        content.Version == context.Version && content.Game == context.Game && content.DataHash == context.Data.ContentHash
            && context.FindMap(content.Settings.MapId)?.ContentHash == content.MapHash);
}
