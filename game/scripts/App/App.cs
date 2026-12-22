using Godot;
using Sandbreaker.Net;

namespace Sandbreaker.Game.App;

/// <summary>Always loaded. Owns the content and decides which screen is showing.</summary>
public partial class App : Node
{
    private Node? _screen;

    public static App Instance { get; private set; } = null!;
    public GameEdition Edition { get; private set; } = null!;
    public GameContent Content { get; private set; } = null!;

    /// <summary>What lobbies, matches and replays need to know about this installation.</summary>
    public GameContext Context { get; private set; } = null!;

    /// <summary>Null when this game does not update itself.</summary>
    public GameUpdates? Updates { get; private set; }

    public override void _EnterTree()
    {
        Instance = this;
        ChooseGame(GameEdition.Main);
        Settings.Load();
        Updates = GameUpdates.Create();
    }

    public override void _ExitTree() => Updates?.Finish();

    public override void _Process(double delta) => Updates?.Process(GetTree());

    /// <summary>Loads another of the games. Screens made before this keep showing the old one.</summary>
    public void ChooseGame(GameEdition edition)
    {
        if (edition == Edition)
        {
            return;
        }
        Edition = edition;
        Loc.Load("en", edition);
        GetWindow().Title = edition.Name;
        Content = new GameContent(edition);
        Context = new GameContext(
            ProjectSettings.GetSetting("application/config/version").AsString(), Content.Data, Content.Maps, SaveUserFile)
        {
            Game = edition.Id,
        };
        Match.ArtLibrary.Unload();
    }

    public override void _Ready() => Settings.Current.Apply();

    /// <summary>Replaces the current screen.</summary>
    public void Show(Node screen)
    {
        _screen?.QueueFree();
        _screen = screen;
        AddChild(screen);
        Updates?.Follow(screen);
    }

    public void StartMatch(IMatchSession session) => Show(new Match.MatchScreen { Session = session });

    public void ShowMainMenu() => Show(new Menus.MainMenu());

    public void ShowGameSelect() => Show(new Menus.GameSelectScreen());

    private static void SaveUserFile(string path, byte[] content)
    {
        string full = ProjectSettings.GlobalizePath($"user://{path}");
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, content);
    }
}
