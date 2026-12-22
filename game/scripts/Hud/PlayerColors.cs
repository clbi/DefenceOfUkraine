using Godot;
using Sandbreaker.Game.Menus;

namespace Sandbreaker.Game.Hud;

/// <summary>Color and symbol by the color index of a player.</summary>
internal static class PlayerColors
{
    public static Color ColorOf(int index) => At(index).Color;
    public static Texture2D SymbolOf(int index) => At(index).Symbol;
    public static Texture2D BadgeOf(int index) => At(index).Badge;

    /// <summary>The player color, lightened when it would be hard to see as a thin line on a dark panel.</summary>
    public static Color OnDark(int index)
    {
        Color color = ColorOf(index);
        return color.Luminance < 0.4f ? color.Lightened(0.3f) : color;
    }

    private static PlayerPalette.Entry At(int index) =>
        PlayerPalette.Entries[Mathf.PosMod(index, PlayerPalette.Entries.Count)];
}
