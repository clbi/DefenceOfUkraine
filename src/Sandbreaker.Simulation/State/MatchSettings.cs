using Sandbreaker.Simulation.Core;

namespace Sandbreaker.Simulation.State;

public enum Controller { Empty, Human, AiEasy, AiNormal, AiHard }

/// <summary>One of the four seats, as chosen in the lobby.</summary>
public sealed class SeatSettings
{
    public Controller Controller;
    public string Name = "";
    public int Faction;

    /// <summary>Seats with the same team number are allies.</summary>
    public int Team;

    /// <summary>Index in the color-blind safe palette of the client.</summary>
    public int Color;

    /// <summary>Index in the start positions of the map.</summary>
    public int StartPosition;

    /// <summary>Starting credits of this seat, or -1 for the common value.</summary>
    public int Credits = -1;

    public void Sync(StateSync s)
    {
        s.Enum(ref Controller);
        s.String(ref Name);
        s.Int(ref Faction);
        s.Int(ref Team);
        s.Int(ref Color);
        s.Int(ref StartPosition);
        s.Int(ref Credits);
    }
}

/// <summary>Everything besides the map and balance data that decides how a match starts.</summary>
public sealed class MatchSettings
{
    public const int SeatCount = 4;

    public ulong Seed;
    public string MapId = "";
    public int StartingCredits;
    public bool SandBeastEnabled = true;

    /// <summary>Pace in percent. The simulation ignores it, only the session clock uses it.</summary>
    public int GameSpeedPercent = 100;

    /// <summary>Campaign mission id, or empty for a skirmish.</summary>
    public string MissionId = "";
    public SeatSettings[] Seats = [new(), new(), new(), new()];

    public void Sync(StateSync s)
    {
        s.ULong(ref Seed);
        s.String(ref MapId);
        s.Int(ref StartingCredits);
        s.Bool(ref SandBeastEnabled);
        s.Int(ref GameSpeedPercent);
        s.String(ref MissionId);
        foreach (SeatSettings seat in Seats)
        {
            seat.Sync(s);
        }
    }

    public byte[] ToBytes()
    {
        var writer = new StateWriter();
        Sync(writer);
        return writer.ToArray();
    }

    public static MatchSettings FromBytes(byte[] data)
    {
        var settings = new MatchSettings();
        settings.Sync(new StateReader(data));
        return settings;
    }
}
