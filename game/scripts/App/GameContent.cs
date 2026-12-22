using Godot;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Game.App;

/// <summary>Balance data and maps of one game, read from the game files.</summary>
public sealed class GameContent(GameEdition edition)
{
    public GameData Data { get; } = new(name => ReadText($"{edition.BalanceFolder}/{name}"));

    /// <summary>Every multiplayer map file in the folder, sorted by id. Adding a file adds a map.</summary>
    public IReadOnlyList<MapData> Maps { get; } = LoadMaps(edition.MapFolder);

    public MapData Map(string id) => Maps.First(map => map.Id == id);

    public static string ReadText(string path)
    {
        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read)
            ?? throw new FileNotFoundException($"{path}: {Godot.FileAccess.GetOpenError()}");
        return file.GetAsText();
    }

    private static List<MapData> LoadMaps(string folder)
    {
        var maps = new List<MapData>();
        foreach (string file in DirAccess.GetFilesAt(folder))
        {
            if (!file.EndsWith(".json", StringComparison.Ordinal))
            {
                continue;
            }
            try
            {
                maps.Add(MapData.Parse(ReadText($"{folder}/{file}")));
            }
            catch (InvalidDataException error)
            {
                GD.PushError($"{file}: {error.Message}");
            }
        }
        maps.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return maps;
    }
}
