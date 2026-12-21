using System.Globalization;
using System.Text.Json;
using Godot;

namespace Sandbreaker.Game.App;

/// <summary>All text the player sees. The keys live in game/locale/en.json.</summary>
public static class Loc
{
    private static Dictionary<string, string> _texts = [];

    public static void Load(string language) =>
        _texts = JsonSerializer.Deserialize<Dictionary<string, string>>(GameContent.ReadText($"res://locale/{language}.json"))!;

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
