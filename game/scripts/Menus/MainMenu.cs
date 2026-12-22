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
        column.Add(Title(App.App.Instance.Edition));
        column.Add(new Control { CustomMinimumSize = new Vector2(0, 50) });

        Button? campaign = App.App.Instance.Edition.HasCampaign
            ? AddEntry("menu.main.campaign", () => App.App.Instance.Show(new Campaign.CampaignScreen()))
            : null;
        Button skirmish = AddEntry("menu.main.skirmish", () => App.App.Instance.Show(new SkirmishScreen()));
        AddEntry("menu.main.multiplayer", () => App.App.Instance.Show(new MultiplayerScreen()));
        AddEntry("menu.main.replays", () => App.App.Instance.Show(new ReplaysScreen()));
        AddEntry("menu.main.settings", () => App.App.Instance.Show(new SettingsScreen()));
        foreach (GameEdition other in GameEdition.All.Where(edition => edition != App.App.Instance.Edition))
        {
            AddEntry(other.IsMain ? "menu.main.main_game" : "menu.main.side_game", () =>
            {
                App.App.Instance.ChooseGame(other);
                App.App.Instance.ShowMainMenu();
            }, other.Name);
        }
        AddEntry("menu.main.quit", () => GetTree().Quit());
        (campaign ?? skirmish).GrabFocus();

        Label version = this.Add(MenuUi.Label(
            Loc.T("menu.main.version", ProjectSettings.GetSetting("application/config/version").AsString()), MenuTheme.MutedLabel));
        version.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, margin: 24);
        version.GrowHorizontal = GrowDirection.Begin;
        version.GrowVertical = GrowDirection.Begin;
        this.Add(new UpdateNotice());

        if (App.App.Instance.Edition == GameEdition.Ukraine)
        {
            Button support = this.Add(MenuUi.Button(
                Loc.T("menu.main.support"), () => App.App.Instance.Show(new SupportScreen()), primary: true));
            support.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, margin: 24);
            support.GrowHorizontal = GrowDirection.Begin;
            support.GrowVertical = GrowDirection.Begin;
            support.Position -= new Vector2(0, 52); // Above the version
        }

        Button AddEntry(string key, Action pressed, params object[] args)
        {
            Button button = column.Add(MenuUi.Button(Loc.T(key, args), pressed));
            button.CustomMinimumSize = new Vector2(460, 72);
            button.ThemeTypeVariation = MenuTheme.EntryButton;
            button.Alignment = HorizontalAlignment.Left;
            button.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            return button;
        }
    }

    /// <summary>The game's name as a picture, or as text while the game has no picture of its own.</summary>
    private static Control Title(GameEdition edition)
    {
        var size = new Vector2(1000, 203);
        if (!edition.HasOwnArt("ui/title.png"))
        {
            Label name = MenuUi.Label(edition.Name, MenuTheme.TitleLabel);
            name.AddThemeFontSizeOverride("font_size", 110);
            name.CustomMinimumSize = size;
            return name;
        }
        return new TextureRect
        {
            Texture = MenuUi.Art("title"),
            CustomMinimumSize = size,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspect,
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
            TextureFilter = TextureFilterEnum.Linear,
        };
    }
}
