using Godot;

namespace Sandbreaker.Game.Menus;

/// <summary>Colors and control styles that all menu screens share.</summary>
public static class MenuTheme
{
    public static readonly Color Text = new("f5e6d0");
    public static readonly Color Muted = new("c2a68c");
    public static readonly Color Accent = new("f5a742");
    public static readonly Color Good = new("9bd66a");
    public static readonly Color Bad = new("ff8a70");
    private static readonly Color Popup = new("221a18");
    private static readonly Color Field = new("2e2421");
    private static readonly Color FieldHover = new("503c30");
    private static readonly Color Ink = new("25150f");

    /// <summary>Theme variations, for <c>Control.ThemeTypeVariation</c>.</summary>
    public const string TitleLabel = "TitleLabel";
    public const string HeadingLabel = "HeadingLabel";
    public const string MutedLabel = "MutedLabel";
    public const string PrimaryButton = "PrimaryButton";
    public const string RowPanel = "RowPanel";

    /// <summary>A drop-down list that only gets a frame under the pointer, for rows with many of them.</summary>
    public const string QuietOption = "QuietOption";

    /// <summary>A line in the main menu, without a box around it.</summary>
    public const string EntryButton = "EntryButton";

    /// <summary>Soft shadow around the pictures in the frames folder, outside of the control itself.</summary>
    private const int Halo = 6;

    private static Theme? _shared;

    public static Theme Shared => _shared ??= Build();

    private static Theme Build()
    {
        var theme = new Theme { DefaultFontSize = 24 };
        Font bold = GD.Load<Font>("res://assets/fonts/SairaCondensed-SemiBold.ttf");
        bold.Fallbacks = [ThemeDB.FallbackFont];
        StyleBoxFlat focus = Outline(Accent);

        theme.SetColor("font_color", "Label", Text);
        AddLabel(TitleLabel, 52, Text, bold);
        AddLabel(HeadingLabel, 27, Accent, bold);
        AddLabel(MutedLabel, 21, Muted, null);

        foreach (string type in new[] { "Button", "OptionButton" })
        {
            theme.SetStylebox("normal", type, Frame("button"));
            theme.SetStylebox("hover", type, Frame("button_hover"));
            theme.SetStylebox("pressed", type, Frame("button_pressed"));
            theme.SetStylebox("hover_pressed", type, Frame("button_pressed"));
            theme.SetStylebox("disabled", type, Frame("button_disabled"));
            theme.SetStylebox("focus", type, focus);
            theme.SetFont("font", type, bold);
            theme.SetFontSize("font_size", type, 25);
            theme.SetColor("font_color", type, Text);
            theme.SetColor("font_hover_color", type, Colors.White);
            theme.SetColor("font_focus_color", type, Text);
            theme.SetColor("font_pressed_color", type, Colors.White);
            theme.SetColor("font_hover_pressed_color", type, Colors.White);
            theme.SetColor("font_disabled_color", type, Muted);
        }
        theme.SetConstant("arrow_margin", "OptionButton", 12);

        theme.SetTypeVariation(QuietOption, "OptionButton");
        var quiet = new StyleBoxEmpty { ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 4, ContentMarginBottom = 4 };
        theme.SetStylebox("normal", QuietOption, quiet);
        theme.SetStylebox("disabled", QuietOption, quiet);

        theme.SetTypeVariation(PrimaryButton, "Button");
        theme.SetStylebox("normal", PrimaryButton, Frame("primary"));
        theme.SetStylebox("hover", PrimaryButton, Frame("primary_hover"));
        theme.SetStylebox("pressed", PrimaryButton, Frame("primary_pressed"));
        theme.SetStylebox("focus", PrimaryButton, Outline(Colors.White));
        foreach (string color in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" })
        {
            theme.SetColor(color, PrimaryButton, Ink);
        }

        theme.SetTypeVariation(EntryButton, "Button");
        theme.SetFontSize("font_size", EntryButton, 38);
        theme.SetStylebox("normal", EntryButton, Entry("entry"));
        foreach (string state in new[] { "hover", "pressed", "hover_pressed" })
        {
            theme.SetStylebox(state, EntryButton, Entry("entry_hover"));
        }
        // The keyboard shows its place in the same way as the pointer.
        theme.SetStylebox("focus", EntryButton, Entry("entry_hover"));

        theme.SetStylebox("normal", "LineEdit", Frame("field"));
        theme.SetStylebox("focus", "LineEdit", focus);
        theme.SetStylebox("read_only", "LineEdit", Frame("button_disabled"));
        theme.SetColor("font_color", "LineEdit", Text);
        theme.SetColor("font_placeholder_color", "LineEdit", Muted);
        theme.SetColor("caret_color", "LineEdit", Accent);

        theme.SetStylebox("panel", "PanelContainer", Frame("panel", 28, 34));
        theme.SetTypeVariation(RowPanel, "PanelContainer");
        theme.SetStylebox("panel", RowPanel, Frame("row", 14));

        theme.SetStylebox("panel", "PopupMenu", Box(Popup, Accent, 1, 8));
        theme.SetStylebox("hover", "PopupMenu", Box(FieldHover, FieldHover, 0));
        theme.SetColor("font_color", "PopupMenu", Text);
        theme.SetColor("font_hover_color", "PopupMenu", Colors.White);
        theme.SetConstant("v_separation", "PopupMenu", 14);

        theme.SetStylebox("slider", "HSlider", Bar(Field));
        theme.SetStylebox("grabber_area", "HSlider", Bar(Accent));
        theme.SetStylebox("grabber_area_highlight", "HSlider", Bar(Accent));

        theme.SetStylebox("panel", "ScrollContainer", new StyleBoxEmpty());
        theme.SetConstant("separation", "HBoxContainer", 14);
        theme.SetConstant("separation", "VBoxContainer", 14);
        theme.SetConstant("h_separation", "GridContainer", 20);
        theme.SetConstant("v_separation", "GridContainer", 14);
        return theme;

        void AddLabel(string name, int size, Color color, Font? font)
        {
            theme.SetTypeVariation(name, "Label");
            theme.SetFontSize("font_size", name, size);
            theme.SetColor("font_color", name, color);
            if (font is not null)
            {
                theme.SetFont("font", name, font);
            }
        }
    }

    /// <summary>A picture of worn metal that keeps its rounded corners at every size.</summary>
    private static StyleBoxTexture Frame(string name, int margin = 0, int corner = 23)
    {
        var box = new StyleBoxTexture { Texture = MenuUi.Art($"frames/{name}") };
        box.SetTextureMarginAll(corner);
        box.SetExpandMarginAll(Halo);
        box.ContentMarginLeft = box.ContentMarginRight = margin > 0 ? margin : 20;
        box.ContentMarginTop = box.ContentMarginBottom = margin > 0 ? margin : 4;
        return box;
    }

    /// <summary>The row of a player, in the player color at the left.</summary>
    public static StyleBox SeatFrame(Color color)
    {
        StyleBoxTexture box = Frame("seat", 12, 24);
        box.SetExpandMarginAll(0);
        box.TextureMarginRight = 60;
        // Bright colors are held back, so that the pale text stays readable.
        box.ModulateColor = color.Lerp(Colors.White, 0.12f).Darkened(color.Luminance * 0.45f);
        return box;
    }

    private static StyleBoxTexture Entry(string name) => new()
    {
        Texture = MenuUi.Art($"frames/{name}"),
        ContentMarginLeft = 28,
        ContentMarginRight = 28,
    };

    private static StyleBoxFlat Outline(Color color)
    {
        StyleBoxFlat box = Box(Colors.Transparent, color, 2);
        box.DrawCenter = false;
        box.SetCornerRadiusAll(15);
        return box;
    }

    private static StyleBoxFlat Box(Color fill, Color border, int borderWidth, int margin = 0)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(borderWidth);
        box.SetCornerRadiusAll(10);
        box.ContentMarginLeft = box.ContentMarginRight = margin > 0 ? margin : 16;
        box.ContentMarginTop = box.ContentMarginBottom = margin > 0 ? margin : 8;
        return box;
    }

    private static StyleBoxFlat Bar(Color fill)
    {
        var box = new StyleBoxFlat { BgColor = fill, ContentMarginTop = 4, ContentMarginBottom = 4 };
        box.SetCornerRadiusAll(4);
        return box;
    }
}
