using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Audio;

namespace Sandbreaker.Game.Menus;

public partial class MainMenu : Control
{
    public override void _Ready()
    {
        Theme = MenuTheme.Shared;
        TextureFilter = TextureFilterEnum.Linear;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MenuScreen.AddBackground(this);
        GameAudio.Instance.PlayMusic("music_main_theme");

        VBoxContainer column = this.Add(new VBoxContainer { Position = new Vector2(110, 120) });
        column.CustomMinimumSize = new Vector2(420, 0);
        column.AddThemeConstantOverride("separation", 6);
        column.Add(new TextureRect
        {
            Texture = MenuUi.Art("title"),
            CustomMinimumSize = new Vector2(1000, 203),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspect,
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
            TextureFilter = TextureFilterEnum.Linear,
        });
        column.Add(new Control { CustomMinimumSize = new Vector2(0, 50) });

        Button first = AddEntry("menu.main.campaign", () => App.App.Instance.Show(new Campaign.CampaignScreen()));
        AddEntry("menu.main.skirmish", () => App.App.Instance.Show(new SkirmishScreen()));
        AddEntry("menu.main.multiplayer", () => App.App.Instance.Show(new MultiplayerScreen()));
        AddEntry("menu.main.replays", () => App.App.Instance.Show(new ReplaysScreen()));
        AddEntry("menu.main.settings", () => App.App.Instance.Show(new SettingsScreen()));
        AddEntry("menu.main.quit", () => GetTree().Quit());
        first.GrabFocus();

        Label version = this.Add(MenuUi.Label(
            Loc.T("menu.main.version", ProjectSettings.GetSetting("application/config/version").AsString()), MenuTheme.MutedLabel));
        version.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, margin: 24);
        version.GrowHorizontal = GrowDirection.Begin;
        version.GrowVertical = GrowDirection.Begin;

        Button AddEntry(string key, Action pressed)
        {
            Button button = column.Add(MenuUi.Button(Loc.T(key), pressed));
            button.CustomMinimumSize = new Vector2(460, 72);
            button.ThemeTypeVariation = MenuTheme.EntryButton;
            button.Alignment = HorizontalAlignment.Left;
            button.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            return button;
        }
    }
}
