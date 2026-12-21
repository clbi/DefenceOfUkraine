using Godot;
using Sandbreaker.Net;

namespace Sandbreaker.Game.App;

/// <summary>Always loaded. Owns the content and decides which screen is showing.</summary>
public partial class App : Node
{
    private Node? _screen;

    public static App Instance { get; private set; } = null!;
    public GameContent Content { get; private set; } = null!;

    /// <summary>What lobbies, matches and replays need to know about this installation.</summary>
    public GameContext Context { get; private set; } = null!;

    public override void _EnterTree()
    {
        Instance = this;
        Loc.Load("en");
        Settings.Load();
        Content = new GameContent();
        Context = new GameContext(
            ProjectSettings.GetSetting("application/config/version").AsString(), Content.Data, Content.Maps, SaveUserFile);
    }

    public override void _Ready() => Settings.Current.Apply();

    /// <summary>Replaces the current screen.</summary>
    public void Show(Node screen)
    {
        _screen?.QueueFree();
        _screen = screen;
        AddChild(screen);
    }

    public void StartMatch(IMatchSession session) => Show(new Match.MatchScreen { Session = session });

    public void ShowMainMenu() => Show(new Menus.MainMenu());

    private static void SaveUserFile(string path, byte[] content)
    {
        string full = ProjectSettings.GlobalizePath($"user://{path}");
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, content);
    }
}
