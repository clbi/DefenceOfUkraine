using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Menus;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Game.Hud;

/// <summary>Colors, theme and small building blocks shared by all parts of the HUD.</summary>
internal static class HudStyle
{
    public static readonly Color Panel = new("1d1612");
    public static readonly Color PanelLight = new("33271d");
    public static readonly Color Border = new("5d4833");
    public static readonly Color Accent = new("e8b45c");
    public static readonly Color Text = new("f4e9d6");
    public static readonly Color Muted = new("b8a58b");
    public static readonly Color Good = new("7ccb6e");
    public static readonly Color Warning = new("f0bc28");
    public static readonly Color Danger = new("ff7360");

    public static Theme Theme { get; } = MakeTheme();

    /// <summary>A picture in assets/art/ui, without the file ending.</summary>
    public static Texture2D Art(string name) => MenuUi.Art(name);
    public static Texture2D Icon(string name) => Art($"icons/{name}");

    public static string Clock(int ticks)
    {
        int seconds = Math.Max(0, ticks) / WorldMath.TicksPerSecond;
        return seconds >= 3600
            ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}"
            : $"{seconds / 60}:{seconds % 60:00}";
    }

    public static string UnitName(string id) => Loc.T($"unit.{id}.name");

    /// <summary>For example "2 Leopard 2A6, 1 CAESAR".</summary>
    public static string Contents(ReinforcementPackage package) =>
        string.Join(", ", package.Units.Select(entry => $"{entry.Count} {UnitName(entry.Unit)}"));

    public static string BuildingName(string id) => Loc.T($"building.{id}.name");

    public static Label Label(string text = "", int size = 18, Color? color = null)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Text);
        return label;
    }

    public static TextureRect Picture(Texture2D? texture, float size, Color? tint = null) => new()
    {
        Texture = texture,
        CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        Modulate = tint ?? Colors.White,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>The symbol of a player on a field of the player color.</summary>
    public static PanelContainer PlayerChip(int colorIndex, int size = 26)
    {
        Color color = PlayerColors.ColorOf(colorIndex);
        var chip = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        chip.AddThemeStyleboxOverride("panel", Box(color, color.Lightened(0.35f), 1, 4, 3));
        chip.AddChild(Picture(PlayerColors.SymbolOf(colorIndex), size - 8, color.Luminance > 0.45f ? Panel : Colors.White));
        return chip;
    }

    /// <summary>A button that never takes the keyboard focus, so that Space and Enter stay game keys.</summary>
    public static Button Button(Hud hud, string text, Action pressed, string? icon = null, string? tooltip = null)
    {
        var button = new Button
        {
            Text = text,
            FocusMode = Control.FocusModeEnum.None,
            TooltipText = tooltip ?? "",
            CustomMinimumSize = new Vector2(0, 36),
        };
        if (icon is not null)
        {
            button.Icon = Icon(icon);
            button.ExpandIcon = text.Length == 0;
            button.IconAlignment = text.Length == 0 ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            button.AddThemeConstantOverride("icon_max_width", 24);
        }
        button.Pressed += () =>
        {
            hud.Match.Play("ui_click");
            pressed();
        };
        return button;
    }

    public static StyleBoxFlat Box(Color fill, Color? border = null, int borderWidth = 0, int corner = 4, int margin = 8)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border ?? fill };
        box.SetBorderWidthAll(borderWidth);
        box.SetCornerRadiusAll(corner);
        box.SetContentMarginAll(margin);
        return box;
    }

    public static void Clear(Node parent)
    {
        foreach (Node child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    private static Theme MakeTheme()
    {
        var theme = new Theme { DefaultFontSize = 18 };
        theme.SetStylebox("panel", "PanelContainer", Box(new Color(Panel, 0.94f), Border, 2, 6, 12));
        theme.SetStylebox("panel", "TooltipPanel", Box(Panel, Border, 1, 4, 8));
        theme.SetColor("font_color", "TooltipLabel", Text);
        theme.SetFontSize("font_size", "TooltipLabel", 16);

        theme.SetStylebox("normal", "Button", Box(PanelLight, Border, 1, 4, 6));
        theme.SetStylebox("hover", "Button", Box(PanelLight.Lightened(0.12f), Accent, 1, 4, 6));
        theme.SetStylebox("pressed", "Button", Box(Accent, Accent, 1, 4, 6));
        theme.SetStylebox("hover_pressed", "Button", Box(Accent.Lightened(0.15f), Accent, 1, 4, 6));
        theme.SetStylebox("disabled", "Button", Box(Panel, PanelLight, 1, 4, 6));
        foreach (string state in new[] { "font_color", "icon_normal_color", "font_hover_color", "icon_hover_color" })
        {
            theme.SetColor(state, "Button", Text);
        }
        foreach (string state in new[] { "font_pressed_color", "icon_pressed_color", "font_hover_pressed_color", "icon_hover_pressed_color" })
        {
            theme.SetColor(state, "Button", Panel);
        }
        theme.SetColor("font_disabled_color", "Button", new Color(Muted, 0.6f));
        theme.SetColor("icon_disabled_color", "Button", new Color(Muted, 0.4f));

        theme.SetStylebox("normal", "LineEdit", Box(Panel, Accent, 2, 4, 8));
        theme.SetStylebox("focus", "LineEdit", Box(Colors.Transparent, Accent, 2, 4, 8));
        theme.SetColor("font_color", "LineEdit", Text);
        return theme;
    }
}
