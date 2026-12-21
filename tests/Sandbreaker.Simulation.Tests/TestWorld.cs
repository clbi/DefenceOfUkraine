using System.Runtime.CompilerServices;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

/// <summary>Shared helpers: the real balance data and small maps drawn as text.</summary>
internal static class TestWorld
{
    public static string GameDirectory { get; } = Path.GetFullPath(Path.Combine(SourceDirectory(), "../../game"));

    public static GameData Data { get; } = GameData.LoadFromDirectory(Path.Combine(GameDirectory, "data/balance"));

    private static string SourceDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    /// <summary>A square map of one terrain with start positions near the corners.</summary>
    public static MapData FlatMap(int size = 48, char terrain = '#', Action<char[][]>? paint = null)
    {
        char[][] rows = [.. Enumerable.Range(0, size).Select(_ => new string(terrain, size).ToCharArray())];
        paint?.Invoke(rows);
        int far = size - 7;
        return new MapData
        {
            FormatVersion = 1, Id = "test", NameKey = "", DescriptionKey = "", Width = size, Height = size, MaxPlayers = 4,
            Terrain = [.. rows.Select(row => new string(row))],
            StartPositions = [new(6, 6), new(far, far), new(far, 6), new(6, far)],
            MawSpawns = [new(size / 2, size / 2)],
        };
    }

    public static MatchSettings Settings(int players = 2, Controller controller = Controller.Human, ulong seed = 1)
    {
        var settings = new MatchSettings { Seed = seed, StartingCredits = 5000, SandBeastEnabled = false };
        for (int seat = 0; seat < players; seat++)
        {
            settings.Seats[seat] = new SeatSettings
            {
                Controller = controller, Name = $"P{seat}", Team = seat, Color = seat, StartPosition = seat, Faction = seat % 3,
            };
        }
        return settings;
    }

    public static Simulation Create(MapData? map = null, MatchSettings? settings = null) =>
        new(Data, map ?? FlatMap(), settings ?? Settings());

    public static void Run(this Simulation sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            sim.Step([]);
        }
    }
}
