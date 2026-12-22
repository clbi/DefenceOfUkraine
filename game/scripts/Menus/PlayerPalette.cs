using System.Text.Json;
using Godot;
using Sandbreaker.Game.App;

namespace Sandbreaker.Game.Menus;

/// <summary>Colors and symbols of the players, read from the art manifest.</summary>
public static class PlayerPalette
{
    public sealed record Entry(string Id, Color Color, string SymbolId)
    {
        public Texture2D Symbol { get; } = MenuUi.Art($"symbols/{SymbolId}");

        /// <summary>Color and symbol together, on a metal plate.</summary>
        public Texture2D Badge { get; } = MenuUi.Art($"badges/{Id}");
    }

    private static IReadOnlyList<Entry>? _entries;

    public static IReadOnlyList<Entry> Entries => _entries ??= Load();

    private static List<Entry> Load()
    {
        using JsonDocument manifest = JsonDocument.Parse(GameContent.ReadText("res://assets/art/art_manifest.json"));
        return manifest.RootElement.GetProperty("players").EnumerateArray()
            .Select(player => new Entry(
                player.GetProperty("id").GetString()!,
                new Color(player.GetProperty("color").GetString()!),
                player.GetProperty("symbol").GetString()!))
            .ToList();
    }
}
