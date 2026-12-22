using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net;

internal enum MessageType : byte
{
    // From a client.
    Hello, SeatChange, Rename, Loaded, Command, Ack, Checksum, Leave,

    // From the host.
    Welcome, Closed, LobbyUpdate, Start, Rejoin, Frame, Status, Desync,

    // Both ways. The host passes them on.
    Chat, Beacon,
}

/// <summary>One packet. The first byte is the type, the rest is whatever <see cref="Sync"/> lists.</summary>
internal abstract class Message
{
    /// <summary>Longest packet the host accepts from a client: a command for every unit in the match.</summary>
    public const int MaxClientPacket = 16 * 1024;
    public const int MaxNameLength = 20;
    public const int MaxChatLength = 200;

    public abstract MessageType Type { get; }
    public abstract void Sync(StateSync s);

    public byte[] ToPacket()
    {
        var writer = new StateWriter();
        Sync(writer);
        return [(byte)Type, .. writer.ToArray()];
    }

    /// <summary>Throws <see cref="InvalidDataException"/> when the packet is malformed.</summary>
    public static Message Parse(byte[] packet)
    {
        if (packet.Length == 0)
        {
            throw new InvalidDataException("Empty packet.");
        }
        Message message = (MessageType)packet[0] switch
        {
            MessageType.Hello => new HelloMessage(),
            MessageType.SeatChange => new SeatChangeMessage(),
            MessageType.Rename => new RenameMessage(),
            MessageType.Loaded => new LoadedMessage(),
            MessageType.Command => new CommandMessage(),
            MessageType.Ack => new AckMessage(),
            MessageType.Checksum => new ChecksumMessage(),
            MessageType.Leave => new LeaveMessage(),
            MessageType.Welcome => new WelcomeMessage(),
            MessageType.Closed => new ClosedMessage(),
            MessageType.LobbyUpdate => new LobbyUpdateMessage(),
            MessageType.Start => new StartMessage(),
            MessageType.Rejoin => new RejoinMessage(),
            MessageType.Frame => new FrameMessage(),
            MessageType.Status => new StatusMessage(),
            MessageType.Desync => new DesyncMessage(),
            MessageType.Chat => new ChatMessagePacket(),
            MessageType.Beacon => new BeaconMessage(),
            _ => throw new InvalidDataException($"Unknown packet type {packet[0]}."),
        };
        var reader = new StateReader(packet[1..]);
        message.Sync(reader);
        if (!reader.AtEnd)
        {
            throw new InvalidDataException("Unexpected data after a packet.");
        }
        return message;
    }

    /// <summary>Removes control characters and cuts the text to a length.</summary>
    public static string CleanText(string text, int maxLength)
    {
        string clean = new string([.. text.Where(c => !char.IsControl(c))]).Trim();
        if (clean.Length <= maxLength)
        {
            return clean;
        }
        int length = char.IsHighSurrogate(clean[maxLength - 1]) ? maxLength - 1 : maxLength;
        return clean[..length].TrimEnd();
    }
}

/// <summary>Commands that run together in one step on every computer.</summary>
internal sealed class Frame
{
    public int Step;
    public List<GameCommand> Commands = [];

    public void Sync(StateSync s)
    {
        s.Int(ref Step);
        s.ObjectList(Commands, () => new GameCommand(), (item, sync) => item.Sync(sync));
    }
}

/// <summary>First packet on every connection. The host answers with Welcome, Rejoin or Closed.</summary>
internal sealed class HelloMessage : Message
{
    /// <summary><see cref="NextStep"/> of a player who has no running match and needs all of it.</summary>
    public const int NoMatch = -1;

    public string Version = "";
    /// <summary><see cref="GameContext.Game"/>.</summary>
    public string Game = "";
    public string DataHash = "";
    /// <summary>"id:hash" of every map the player has, one per line.</summary>
    public string Maps = "";
    public string Name = "";
    /// <summary>Proof of owning a seat in a running match, or 0.</summary>
    public ulong Ticket;
    public int NextStep = NoMatch;

    public override MessageType Type => MessageType.Hello;

    public static HelloMessage For(GameContext context, string name, ulong ticket, int nextStep) => new()
    {
        Version = context.Version,
        Game = context.Game,
        DataHash = context.Data.ContentHash,
        Maps = string.Join('\n', context.Maps.Select(MapKey)),
        Name = name,
        Ticket = ticket,
        NextStep = nextStep,
    };

    public static string MapKey(MapData map) => $"{map.Id}:{map.ContentHash}";

    public override void Sync(StateSync s)
    {
        // The version stays first, so that other versions can still be told apart.
        s.String(ref Version);
        s.String(ref Game);
        s.String(ref DataHash);
        s.String(ref Maps);
        s.String(ref Name);
        s.ULong(ref Ticket);
        s.Int(ref NextStep);
    }
}

internal enum SeatField { Color, Faction, Team, StartPosition, Ready }

internal sealed class SeatChangeMessage : Message
{
    public SeatField Field;
    public int Value;
    public override MessageType Type => MessageType.SeatChange;
    public override void Sync(StateSync s)
    {
        s.Enum(ref Field);
        s.Int(ref Value);
    }
}

internal sealed class RenameMessage : Message
{
    public string Name = "";
    public override MessageType Type => MessageType.Rename;
    public override void Sync(StateSync s) => s.String(ref Name);
}

/// <summary>The match is set up on this computer and can begin.</summary>
internal sealed class LoadedMessage : Message
{
    public override MessageType Type => MessageType.Loaded;
    public override void Sync(StateSync s) { }
}

internal sealed class CommandMessage : Message
{
    public GameCommand Command = new();
    public override MessageType Type => MessageType.Command;
    public override void Sync(StateSync s) => Command.Sync(s);
}

/// <summary>Tells the host how far a client has come.</summary>
internal sealed class AckMessage : Message
{
    public int NextStep;
    public override MessageType Type => MessageType.Ack;
    public override void Sync(StateSync s) => s.Int(ref NextStep);
}

internal sealed class ChecksumMessage : Message
{
    public int Step;
    public ulong Hash;
    public override MessageType Type => MessageType.Checksum;
    public override void Sync(StateSync s)
    {
        s.Int(ref Step);
        s.ULong(ref Hash);
    }
}

/// <summary>The player chose to leave and will not come back.</summary>
internal sealed class LeaveMessage : Message
{
    public override MessageType Type => MessageType.Leave;
    public override void Sync(StateSync s) { }
}

internal sealed class WelcomeMessage : Message
{
    public int Seat;
    public ulong Ticket;
    public override MessageType Type => MessageType.Welcome;
    public override void Sync(StateSync s)
    {
        s.Int(ref Seat);
        s.ULong(ref Ticket);
    }
}

internal sealed class ClosedMessage : Message
{
    public NetError Error;
    public override MessageType Type => MessageType.Closed;
    public override void Sync(StateSync s) => s.Enum(ref Error);
}

internal sealed class LobbyUpdateMessage : Message
{
    public LobbyState State = new();
    public override MessageType Type => MessageType.LobbyUpdate;
    public override void Sync(StateSync s) => State.Sync(s);
}

internal sealed class StartMessage : Message
{
    public MatchSettings Settings = new();
    public override MessageType Type => MessageType.Start;
    public override void Sync(StateSync s) => Settings.Sync(s);
}

/// <summary>Everything a returning player needs to continue.</summary>
internal sealed class RejoinMessage : Message
{
    public int Seat;
    public MatchSettings Settings = new();
    /// <summary>State before step <see cref="NextStep"/>, or empty when the player still has the match.</summary>
    public byte[] Snapshot = [];
    public int NextStep;
    /// <summary>With a snapshot: all frames so far, for the replay. Without: the frames that were missed.</summary>
    public List<Frame> Frames = [];

    public override MessageType Type => MessageType.Rejoin;
    public override void Sync(StateSync s)
    {
        s.Int(ref Seat);
        Settings.Sync(s);
        s.Bytes(ref Snapshot);
        s.Int(ref NextStep);
        s.ObjectList(Frames, () => new Frame(), (item, sync) => item.Sync(sync));
    }
}

internal sealed class FrameMessage : Message
{
    public Frame Frame = new();
    public override MessageType Type => MessageType.Frame;
    public override void Sync(StateSync s) => Frame.Sync(s);
}

/// <summary>Sent a few times per second during a match, also while it stands still.</summary>
internal sealed class StatusMessage : Message
{
    public SessionState State;
    public int ReconnectMilliseconds;
    public List<int> MissingSeats = [];
    public int[] Pings = new int[MatchSettings.SeatCount];
    public override MessageType Type => MessageType.Status;
    public override void Sync(StateSync s)
    {
        s.Enum(ref State);
        s.Int(ref ReconnectMilliseconds);
        s.IntList(MissingSeats);
        s.IntArray(Pings);
    }
}

/// <summary>A checksum differed after this step. Everybody stops and saves a log.</summary>
internal sealed class DesyncMessage : Message
{
    public int Step;
    public override MessageType Type => MessageType.Desync;
    public override void Sync(StateSync s) => s.Int(ref Step);
}

internal sealed class ChatMessagePacket : Message
{
    public int Seat;
    public bool TeamOnly;
    public string Text = "";
    public override MessageType Type => MessageType.Chat;
    public override void Sync(StateSync s)
    {
        s.Int(ref Seat);
        s.Bool(ref TeamOnly);
        s.String(ref Text);
    }
}

internal sealed class BeaconMessage : Message
{
    public int Seat;
    public int X;
    public int Y;
    public override MessageType Type => MessageType.Beacon;
    public override void Sync(StateSync s)
    {
        s.Int(ref Seat);
        s.Int(ref X);
        s.Int(ref Y);
    }
}
