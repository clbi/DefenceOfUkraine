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
    private static readonly Color Panel = new(0.105f, 0.066f, 0.066f, 0.93f);
    private static readonly Color Field = new("38241f");
    private static readonly Color FieldHover = new("50342a");
    private static readonly Color FieldDisabled = new(0.17f, 0.115f, 0.105f, 0.8f);
    private static readonly Color Edge = new("6e4a38");
    private static readonly Color Ink = new("25150f");

    /// <summary>Theme variations, for <c>Control.ThemeTypeVariation</c>.</summary>
    public const string TitleLabel = "TitleLabel";
    public const string HeadingLabel = "HeadingLabel";
    public const string MutedLabel = "MutedLabel";
    public const string PrimaryButton = "PrimaryButton";
    public const string RowPanel = "RowPanel";

    private static Theme? _shared;

    public static Theme Shared => _shared ??= Build();

    private static Theme Build()
    {
        var theme = new Theme { DefaultFontSize = 24 };
        var bold = new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.7f };
        StyleBoxFlat focus = Box(Colors.Transparent, Accent, 2);
        focus.DrawCenter = false;

        theme.SetColor("font_color", "Label", Text);
        AddLabel(TitleLabel, 52, Text, bold);
        AddLabel(HeadingLabel, 26, Accent, bold);
        AddLabel(MutedLabel, 21, Muted, null);

        foreach (string type in new[] { "Button", "OptionButton" })
        {
            theme.SetStylebox("normal", type, Box(Field, Edge, 2));
            theme.SetStylebox("hover", type, Box(FieldHover, Accent, 2));
            theme.SetStylebox("pressed", type, Box(FieldHover, Accent, 2));
            theme.SetStylebox("hover_pressed", type, Box(FieldHover, Accent, 2));
            theme.SetStylebox("disabled", type, Box(FieldDisabled, FieldDisabled, 2));
            theme.SetStylebox("focus", type, focus);
            theme.SetColor("font_color", type, Text);
            theme.SetColor("font_hover_color", type, Colors.White);
            theme.SetColor("font_focus_color", type, Text);
            theme.SetColor("font_pressed_color", type, Colors.White);
            theme.SetColor("font_hover_pressed_color", type, Colors.White);
            theme.SetColor("font_disabled_color", type, Muted);
        }
        theme.SetConstant("arrow_margin", "OptionButton", 12);

        theme.SetTypeVariation(PrimaryButton, "Button");
        theme.SetStylebox("normal", PrimaryButton, Box(Accent, Accent, 2));
        theme.SetStylebox("hover", PrimaryButton, Box(Accent.Lightened(0.25f), Colors.White, 2));
        theme.SetStylebox("pressed", PrimaryButton, Box(Accent.Darkened(0.15f), Accent, 2));
        StyleBoxFlat primaryFocus = Box(Colors.Transparent, Colors.White, 2);
        primaryFocus.DrawCenter = false;
        theme.SetStylebox("focus", PrimaryButton, primaryFocus);
        theme.SetFont("font", PrimaryButton, bold);
        foreach (string color in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" })
        {
            theme.SetColor(color, PrimaryButton, Ink);
        }

        theme.SetStylebox("normal", "LineEdit", Box(Field, Edge, 2));
        theme.SetStylebox("focus", "LineEdit", focus);
        theme.SetStylebox("read_only", "LineEdit", Box(FieldDisabled, FieldDisabled, 2));
        theme.SetColor("font_color", "LineEdit", Text);
        theme.SetColor("font_placeholder_color", "LineEdit", Muted);
        theme.SetColor("caret_color", "LineEdit", Accent);

        theme.SetStylebox("panel", "PanelContainer", Box(Panel, Edge, 2, 28));
        theme.SetTypeVariation(RowPanel, "PanelContainer");
        theme.SetStylebox("panel", RowPanel, Box(Field with { A = 0.55f }, Colors.Transparent, 0, 12));

        theme.SetStylebox("panel", "PopupMenu", Box(Panel with { A = 1 }, Accent, 2, 8));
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

    private static StyleBoxFlat Box(Color fill, Color border, int borderWidth, int margin = 0)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(borderWidth);
        box.SetCornerRadiusAll(3);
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
