using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Audio;

namespace Sandbreaker.Game.Menus;

/// <summary>First screen: the main game, large, and next to it the side games.</summary>
public partial class GameSelectScreen : Control
{
    private static readonly Vector2 MainPicture = new(1000, 620);
    private static readonly Vector2 SidePicture = new(440, 270);

    public override void _Ready()
    {
        Theme = MenuTheme.Shared;
        TextureFilter = TextureFilterEnum.Linear;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MenuScreen.AddBackground(this).Modulate = new Color(0.4f, 0.38f, 0.38f);
        GameAudio.Instance.PlayMusic("music_main_theme");

        VBoxContainer page = this.Add(new CenterContainer()).Add(new VBoxContainer());
        page.GetParent<Control>().SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        page.AddThemeConstantOverride("separation", 28);
        HBoxContainer row = page.Add(new HBoxContainer());
        row.AddThemeConstantOverride("separation", 48);
        foreach (GameEdition edition in GameEdition.All)
        {
            Button choice = AddChoice(row, edition);
            if (edition.IsMain)
            {
                choice.GrabFocus();
            }
        }

        Button quit = page.Add(MenuUi.Button(Loc.T("menu.main.quit"), () => GetTree().Quit()));
        quit.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        this.Add(new UpdateNotice());
    }

    /// <summary>The picture can be clicked as well as the button below it.</summary>
    private static Button AddChoice(Control row, GameEdition edition)
    {
        Vector2 size = edition.IsMain ? MainPicture : SidePicture;
        PanelContainer panel = row.Add(new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkEnd });
        VBoxContainer box = panel.Add(new VBoxContainer());
        if (!edition.IsMain)
        {
            box.Add(MenuUi.Label(Loc.T("menu.games.side_game"), MenuTheme.HeadingLabel));
        }
        TextureRect picture = box.Add(new TextureRect
        {
            Texture = Picture(edition),
            CustomMinimumSize = size,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            ClipContents = true,
            MouseFilter = MouseFilterEnum.Stop,
            MouseDefaultCursorShape = CursorShape.PointingHand,
        });
        if (edition.HasOwnArt("ui/title.png"))
        {
            TextureRect title = picture.Add(new TextureRect
            {
                Texture = GD.Load<Texture2D>(edition.ArtPath("ui/title.png")),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore,
            });
            title.Size = new Vector2(size.X * 0.8f, size.Y * 0.25f);
            title.Position = new Vector2(size.X * 0.1f, size.Y * 0.03f);
        }
        Label about = box.Add(MenuUi.Paragraph(Loc.T($"game.{edition.Id}.about")));
        about.CustomMinimumSize = new Vector2(size.X, 0);
        Button button = box.Add(MenuUi.Button(Loc.T("menu.games.play", edition.Name), Choose, primary: edition.IsMain));
        button.CustomMinimumSize = new Vector2(0, edition.IsMain ? 84 : 56);
        picture.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                GameAudio.Instance.Play("ui_click");
                Choose();
            }
        };
        return button;

        void Choose()
        {
            App.App.Instance.ChooseGame(edition);
            App.App.Instance.ShowMainMenu();
        }
    }

    /// <summary>The game's picture for this screen, or its menu background while it has none.</summary>
    private static Texture2D Picture(GameEdition edition)
    {
        string own = edition.ArtPath($"ui/games/{edition.Id}.png");
        return GD.Load<Texture2D>(ResourceLoader.Exists(own) ? own : edition.ArtPath("ui/menu_background.png"));
    }
}
