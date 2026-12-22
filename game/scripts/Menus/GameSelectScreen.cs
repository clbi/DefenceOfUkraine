using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Audio;

namespace Sandbreaker.Game.Menus;

/// <summary>First screen: which of the games to play.</summary>
public partial class GameSelectScreen : Control
{
    private static readonly Vector2 PictureSize = new(700, 525);

    public override void _Ready()
    {
        Theme = MenuTheme.Shared;
        TextureFilter = TextureFilterEnum.Linear;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MenuScreen.AddBackground(this).Modulate = new Color(0.4f, 0.38f, 0.38f);
        GameAudio.Instance.PlayMusic("music_main_theme");

        VBoxContainer page = this.Add(new CenterContainer()).Add(new VBoxContainer());
        page.GetParent<Control>().SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        page.AddThemeConstantOverride("separation", 36);
        Label heading = page.Add(MenuUi.Label(Loc.T("menu.games.title"), MenuTheme.TitleLabel));
        heading.HorizontalAlignment = HorizontalAlignment.Center;

        HBoxContainer row = page.Add(new HBoxContainer());
        row.AddThemeConstantOverride("separation", 48);
        foreach (GameEdition edition in GameEdition.All)
        {
            Button choice = AddChoice(row, edition);
            if (edition == App.App.Instance.Edition)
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
        VBoxContainer box = row.Add(new PanelContainer()).Add(new VBoxContainer());
        TextureRect picture = box.Add(new TextureRect
        {
            Texture = Picture(edition),
            CustomMinimumSize = PictureSize,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            ClipContents = true,
            MouseFilter = MouseFilterEnum.Stop,
            MouseDefaultCursorShape = CursorShape.PointingHand,
        });
        Label about = box.Add(MenuUi.Paragraph(Loc.T($"game.{edition.Id}.about")));
        about.CustomMinimumSize = new Vector2(PictureSize.X, 64);
        Button button = box.Add(MenuUi.Button(edition.Name, Choose, primary: true));
        button.CustomMinimumSize = new Vector2(0, 72);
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
