using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Audio;

namespace Sandbreaker.Game.Menus;

/// <summary>A menu page: background, title, room for content, and a bottom row with a way back.</summary>
public abstract partial class MenuScreen : Control
{
    protected const int Margin = 72;

    protected VBoxContainer Body { get; private set; } = null!;

    /// <summary>Bottom row. Buttons added here end up to the right of the back button.</summary>
    protected HBoxContainer Footer { get; private set; } = null!;

    protected abstract string Title { get; }
    protected virtual string Music => "music_main_theme";
    protected virtual string BackText => Loc.T("menu.back");

    public override void _Ready()
    {
        Theme = MenuTheme.Shared;
        TextureFilter = TextureFilterEnum.Linear;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // Darker than on the start page, so that the text is easy to read.
        AddBackground(this).Modulate = new Color(0.55f, 0.52f, 0.52f);

        var margin = new MarginContainer();
        foreach (string side in new[] { "left", "top", "right", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", side is "left" or "right" ? Margin : 44);
        }
        this.Add(margin).SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        VBoxContainer page = margin.Add(new VBoxContainer());
        page.AddThemeConstantOverride("separation", 24);
        page.Add(MenuUi.Label(Title, MenuTheme.TitleLabel));
        Body = page.Add(new VBoxContainer().Tall());
        Footer = page.Add(new HBoxContainer());
        Footer.Add(MenuUi.Button(BackText, GoBack, sound: "ui_back"));
        Footer.Add(new Control().Wide());
        GameAudio.Instance.PlayMusic(Music);
        Build();
    }

    public static TextureRect AddBackground(Control screen)
    {
        TextureRect background = screen.Add(new TextureRect
        {
            Texture = MenuUi.Art("menu_background"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            TextureFilter = TextureFilterEnum.Linear,
        });
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        return background;
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input.IsActionPressed("ui_cancel"))
        {
            AcceptEvent();
            GameAudio.Instance.Play("ui_back");
            GoBack();
        }
    }

    protected abstract void Build();

    protected virtual void GoBack() => App.App.Instance.ShowMainMenu();
}
