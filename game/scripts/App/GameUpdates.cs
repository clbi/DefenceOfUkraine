using System.Diagnostics;
using Godot;
using Sandbreaker.Game.Match;
using Sandbreaker.Net;

namespace Sandbreaker.Game.App;

/// <summary>
/// Keeps the game up to date from the releases on GitHub. It downloads while the player is in the
/// menus, and installs when the game exits. See "Releases and updates" in docs/development.md.
/// </summary>
public sealed class GameUpdates : IDisposable
{
    /// <summary>The only place with the address of the repository.</summary>
    private const string Releases = "https://github.com/clbi/DefenceOfUkraine/releases/";

    private readonly string _program = OS.GetExecutablePath();
    private readonly Updater _updater;
    private readonly string? _afterUpdate;
    private bool _paused = true;
    private bool _restart;

    private GameUpdates(Uri releases, string? afterUpdate = null)
    {
        _afterUpdate = afterUpdate;
        _updater = new Updater(
            releases, CurrentVersion, _program, ProjectSettings.GlobalizePath("user://updates"), text => GD.Print(text));
        _updater.Start();
    }

    public static Version CurrentVersion { get; } =
        Version.Parse(ProjectSettings.GetSetting("application/config/version").AsString());

    public UpdateState State => _updater.State;
    public Version? Newer => _updater.Newer;
    public int Percent => _updater.Percent;

    /// <summary>
    /// Null when this game does not update itself: in the editor, without a window, and in builds that
    /// were not made for a release. Those have a version that ends with 0.
    /// <c>--update-from ADDRESS</c> takes the releases from somewhere else, for testing, and
    /// <c>--after-update "ARGUMENTS"</c> then restarts by itself into the new version with those arguments,
    /// or quits with exit code 1 when there is none.
    /// </summary>
    public static GameUpdates? Create()
    {
        string[] args = OS.GetCmdlineUserArgs();
        if (Skirmish.Option(args, "--update-from") is { } address)
        {
            return new GameUpdates(new Uri(address), Skirmish.Option(args, "--after-update"));
        }
        bool isRelease = OS.HasFeature("template") && OS.HasFeature("windows") && CurrentVersion.Build > 0;
        return isRelease && DisplayServer.GetName() != "headless" ? new GameUpdates(new Uri(Releases)) : null;
    }

    /// <summary>
    /// Called for every new screen. Nothing is downloaded or installed during a match or in a lobby:
    /// it would slow the match down, and a player who comes back must still have the host's version.
    /// </summary>
    public void Follow(Node screen)
    {
        _paused = screen is MatchScreen or Menus.LobbyScreen;
        if (_paused)
        {
            _updater.Pause();
        }
        else
        {
            _updater.Resume();
        }
    }

    public void Process(SceneTree tree)
    {
        if (_afterUpdate is null || _paused || _restart || _updater.IsWorking)
        {
            return;
        }
        if (State == UpdateState.Ready)
        {
            Restart(tree);
        }
        else
        {
            tree.Quit(1);
        }
    }

    /// <summary>Quits, installs and starts the new version.</summary>
    public void Restart(SceneTree tree)
    {
        _restart = true;
        tree.Quit();
    }

    public static void OpenDownloadPage() => OS.ShellOpen($"{Releases}latest");

    /// <summary>The last thing the game does, because it cannot read its own files after an update.</summary>
    public void Finish()
    {
        if (!_paused)
        {
            _updater.Install();
        }
        Dispose();
        if (_restart)
        {
            StartAfterExit();
        }
    }

    /// <summary>
    /// Starts the program when this one is gone. Until then Windows keeps the .NET files locked that a
    /// new version unpacks over the old ones when it starts, so something else has to do the waiting.
    /// </summary>
    private void StartAfterExit()
    {
        // Only .NET calls: commands such as Start-Process are missing when the game was started from a
        // newer PowerShell, which leaves its own module folders in the environment.
        const string Script = """
            $ErrorActionPreference = 'Stop'
            try {
                try { $null = [Diagnostics.Process]::GetProcessById($env:GAME_PROCESS).WaitForExit(60000) } catch { }
                $game = [Diagnostics.ProcessStartInfo]::new($env:GAME_PROGRAM, $env:GAME_ARGUMENTS)
                $game.UseShellExecute = $false
                $null = [Diagnostics.Process]::Start($game)
            } catch { [IO.File]::WriteAllText($env:GAME_LOG, "$_") }
            """;
        ProcessStartInfo info = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("powershell.exe", ["-NoProfile", "-NonInteractive", "-Command", Script])
            : new ProcessStartInfo(_program, _afterUpdate ?? "");
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.Environment["GAME_PROCESS"] = $"{System.Environment.ProcessId}";
        info.Environment["GAME_PROGRAM"] = _program;
        info.Environment["GAME_ARGUMENTS"] = _afterUpdate ?? "";
        info.Environment["GAME_LOG"] = ProjectSettings.GlobalizePath("user://updates/restart.log");
        System.Diagnostics.Process.Start(info)?.Dispose();
    }

    public void Dispose() => _updater.Dispose();
}
