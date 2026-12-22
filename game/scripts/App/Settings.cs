using System.Text.Json;
using Godot;
using Sandbreaker.Game.Audio;

namespace Sandbreaker.Game.App;

public enum DisplayMode { Windowed, Fullscreen }

/// <summary>Choices the player makes once for all matches. Kept in user://settings.json.</summary>
public sealed class Settings
{
    public const int MaxNameLength = 20;
    private const string DefaultRelayServer = "wss://dou.tootit.se";
    private const string Path = "user://settings.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Buses the player can set the volume of, in the order of the settings screen.</summary>
    public static readonly IReadOnlyList<string> VolumeBuses = ["Master", "Music", "Sfx", "Voice", "Ui", "Ambience"];

    public static Settings Current { get; private set; } = new();

    /// <summary>Raised after a change has been applied, so that a running match can follow it.</summary>
    public static event Action? Changed;

    public string PlayerName { get; set; } = "";

    /// <summary>What the player typed or picked last to join a game: a room code or an address.</summary>
    public string LastAddress { get; set; } = "";

    /// <summary>Another relay server than the usual one, such as ws://localhost:8080, or empty.</summary>
    public string RelayServer { get; set; } = "";

    /// <summary>Lets the player back into the last network match after a crash.</summary>
    public ulong LastTicket { get; set; }
    public DisplayMode DisplayMode { get; set; } = DisplayMode.Windowed;
    public bool VSync { get; set; } = true;

    /// <summary>Volume of each bus from 0 to 1. A missing bus is at full volume.</summary>
    public Dictionary<string, float> Volumes { get; set; } = [];

    /// <summary>Scroll the map when the pointer touches the edge of the screen.</summary>
    public bool EdgeScroll { get; set; } = true;

    /// <summary>Speed of the map scrolling in percent.</summary>
    public int ScrollSpeedPercent { get; set; } = 100;

    /// <summary>The server that lets friends play from home with a room code. See server/README.md.</summary>
    public Uri RelayAddress() =>
        Uri.TryCreate(RelayServer, UriKind.Absolute, out Uri? other) && other.Scheme is "ws" or "wss"
            ? other
            : new Uri(DefaultRelayServer);

    public float VolumeOf(string bus) => Volumes.GetValueOrDefault(bus, 1f);

    public static void Load()
    {
        if (Godot.FileAccess.FileExists(Path))
        {
            try
            {
                Current = JsonSerializer.Deserialize<Settings>(GameContent.ReadText(Path)) ?? new Settings();
            }
            catch (Exception error) when (error is JsonException or IOException)
            {
                GD.PushWarning($"Settings could not be read, using the defaults: {error.Message}");
            }
        }
        Current.Repair();
    }

    /// <summary>Writes the settings to disk.</summary>
    public void Save()
    {
        Repair();
        using var file = Godot.FileAccess.Open(Path, Godot.FileAccess.ModeFlags.Write);
        if (file is null)
        {
            GD.PushWarning($"Settings could not be saved: {Godot.FileAccess.GetOpenError()}");
            return;
        }
        file.StoreString(JsonSerializer.Serialize(this, JsonOptions));
    }

    /// <summary>Makes the window and the sound follow the settings.</summary>
    public void Apply()
    {
        ApplyDisplay();
        foreach (string bus in VolumeBuses)
        {
            GameAudio.Instance.SetBusVolume(bus, VolumeOf(bus));
        }
        Changed?.Invoke();
    }

    private void ApplyDisplay()
    {
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }
        // Only touch what differs, so that starting the game never moves or resizes the window.
        bool fullscreen = DisplayServer.WindowGetMode()
            is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        if (fullscreen != (DisplayMode == DisplayMode.Fullscreen))
        {
            DisplayServer.WindowSetMode(fullscreen ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);
        }
        DisplayServer.WindowSetVsyncMode(VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
    }

    /// <summary>A file edited by hand must not break the game.</summary>
    private void Repair()
    {
        PlayerName = CleanName(PlayerName);
        LastAddress = LastAddress?.Trim() ?? "";
        RelayServer = RelayServer?.Trim() ?? "";
        if (!Enum.IsDefined(DisplayMode))
        {
            DisplayMode = DisplayMode.Windowed;
        }
        ScrollSpeedPercent = Math.Clamp(ScrollSpeedPercent, 25, 300);
        var volumes = new Dictionary<string, float>();
        foreach (string bus in VolumeBuses)
        {
            float volume = Volumes?.GetValueOrDefault(bus, 1f) ?? 1f;
            volumes[bus] = float.IsFinite(volume) ? Math.Clamp(volume, 0f, 1f) : 1f;
        }
        Volumes = volumes;
    }

    private static string CleanName(string? name)
    {
        name = name?.Trim() ?? "";
        if (name.Length == 0)
        {
            name = Loc.T("menu.settings.default_name");
        }
        return name.Length <= MaxNameLength ? name : name[..MaxNameLength].TrimEnd();
    }
}
