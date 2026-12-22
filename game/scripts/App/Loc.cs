using System.Globalization;
using System.Text.Json;
using Godot;

namespace Sandbreaker.Game.App;

/// <summary>
/// All text the player sees. The keys live in game/locale/en.json. A game with a folder of its own
/// there replaces the texts that differ.
/// </summary>
public static class Loc
{
    private static Dictionary<string, string> _texts = [];

    public static void Load(string language, GameEdition edition)
    {
        _texts = Read($"{language}.json");
        if (edition.Folder.Length > 0)
        {
            foreach ((string key, string text) in Read($"{edition.Folder}{language}.json"))
            {
                _texts[key] = text;
            }
        }

        static Dictionary<string, string> Read(string file) =>
            JsonSerializer.Deserialize<Dictionary<string, string>>(GameContent.ReadText($"res://locale/{file}"))!;
    }

    public static bool Has(string key) => _texts.ContainsKey(key);

    /// <summary>Text for a key. Arguments replace {0}, {1} and so on.</summary>
    public static string T(string key, params object[] args)
    {
        if (!_texts.TryGetValue(key, out string? text))
        {
            GD.PushWarning($"Missing text: {key}");
            return key;
        }
        return args.Length == 0 ? text : string.Format(CultureInfo.InvariantCulture, text, args);
    }
}
