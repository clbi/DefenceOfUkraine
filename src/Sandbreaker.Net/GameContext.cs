using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Net;

/// <summary>
/// What every lobby, match and replay needs to know about this installation of the game.
/// </summary>
/// <param name="version">Version shown to players, for example 0.1.0.</param>
/// <param name="data">The balance data.</param>
/// <param name="maps">All multiplayer maps.</param>
/// <param name="saveFile">Saves a file. The path is relative to the user folder, with forward slashes.</param>
/// <param name="clock">Only used for dates in file names. Defaults to the system clock.</param>
public sealed class GameContext(
    string version, GameData data, IReadOnlyList<MapData> maps, Action<string, byte[]>? saveFile = null, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    /// <summary>Which of the games in this program it is. Only players of the same one can meet.</summary>
    public string Game { get; init; } = "sandbreaker";

    public GameData Data { get; } = data;
    public IReadOnlyList<MapData> Maps { get; } = maps;

    /// <summary>
    /// The version together with the exact build of the simulation, because two builds of the same
    /// version may still follow different rules.
    /// </summary>
    public string Version { get; } =
        $"{version}+{typeof(Simulation.Simulation).Module.ModuleVersionId.ToString("N")[..8]}";

    internal DateTimeOffset Now => _clock.GetLocalNow();

    public MapData? FindMap(string id) => Maps.FirstOrDefault(map => map.Id == id);

    /// <summary>Saves a file and returns its path, or null when saving is off or fails.</summary>
    internal string? Save(string folder, string extension, byte[] content)
    {
        if (saveFile is null)
        {
            return null;
        }
        string path = $"{folder}/{Now:yyyy-MM-dd_HH-mm-ss}{extension}";
        try
        {
            saveFile(path, content);
            return path;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
