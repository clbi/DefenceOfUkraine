using Godot;

namespace Sandbreaker.Game.Audio;

/// <summary>
/// Always loaded. Plays sounds by their id in game/audio/audio.json and keeps to the limits set
/// there, so callers can ask for a sound as often as they like.
/// </summary>
public partial class GameAudio : Node
{
    public static readonly IReadOnlyList<string> Buses = ["Music", "Sfx", "Ui", "Voice", "Ambience"];

    private const float HearingDistance = 1500;
    private const double MusicFadeSeconds = 2;
    private const float Silent = -60;

    private readonly List<Voice> _voices = [];
    private readonly Dictionary<string, ulong> _lastStart = [];
    private Dictionary<string, SoundDef> _sounds = [];
    private AudioStreamPlayer? _music;
    private AudioStreamPlayer? _announcer;
    private readonly Queue<string> _announcements = new();

    public static GameAudio Instance { get; private set; } = null!;

    /// <summary>Id of the music that is playing, or empty.</summary>
    public string CurrentMusic { get; private set; } = "";

    /// <summary>
    /// Faction whose people speak. Voices use the faction's own recordings, named
    /// voice_&lt;faction&gt;_&lt;line&gt; in audio.json, and the shared ones where it has none.
    /// </summary>
    public string VoiceFaction { get; set; } = "";

    /// <summary>A player node and the sound it plays now.</summary>
    private sealed class Voice
    {
        public required Node Node { get; init; }
        public string SoundId = "";
        public bool IsLoop;

        public bool Playing => Node is AudioStreamPlayer2D positional
            ? positional.Playing : ((AudioStreamPlayer)Node).Playing;

        public void Stop()
        {
            if (Node is AudioStreamPlayer2D positional)
            {
                positional.Stop();
            }
            else
            {
                ((AudioStreamPlayer)Node).Stop();
            }
            IsLoop = false;
        }
    }

    public override void _EnterTree()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
        foreach (string bus in Buses)
        {
            if (AudioServer.GetBusIndex(bus) < 0)
            {
                AudioServer.AddBus();
                AudioServer.SetBusName(AudioServer.BusCount - 1, bus);
            }
        }
        _sounds = SoundLibrary.Load();
    }

    public bool Has(string id) => _sounds.ContainsKey(id);

    /// <summary>Volume of a bus from 0 (silent) to 1.</summary>
    public void SetBusVolume(string bus, float volume)
    {
        int index = AudioServer.GetBusIndex(bus);
        AudioServer.SetBusMute(index, volume <= 0.001f);
        AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(Mathf.Max(volume, 0.001f)));
    }

    /// <summary>
    /// Plays a sound once. Positional sounds come from <paramref name="worldPixels"/> and are
    /// skipped when they are too far from the camera to be heard.
    /// </summary>
    public void Play(string id, Vector2? worldPixels = null)
    {
        if (Find(id) is not { } sound)
        {
            GD.PushWarning($"Unknown sound: {id}");
            return;
        }
        if (sound.Bus == "Voice" && !IsUnitLine(id))
        {
            Announce(id);
            return;
        }
        bool positional = sound.Positional && worldPixels.HasValue;
        if (positional && DistanceToCamera(worldPixels!.Value) > HearingDistance)
        {
            return;
        }
        ulong now = Time.GetTicksMsec();
        if (_lastStart.TryGetValue(id, out ulong last) && now - last < (ulong)sound.CooldownMs)
        {
            return;
        }
        if (_voices.Count(voice => voice.SoundId == id && voice.Playing) >= sound.MaxInstances)
        {
            return;
        }
        _lastStart[id] = now;
        Start(id, sound, positional ? worldPixels : null);
    }

    /// <summary>
    /// Keeps a looping sound going at the places closest to the camera. Call it regularly with
    /// every place that makes the sound, and with none to end it.
    /// </summary>
    public void SetLoop(string id, List<Vector2> places)
    {
        SoundDef sound = _sounds[id];
        places.RemoveAll(place => DistanceToCamera(place) > HearingDistance);
        places.Sort((a, b) => DistanceToCamera(a).CompareTo(DistanceToCamera(b)));
        int wanted = Math.Min(places.Count, sound.MaxInstances);
        int index = 0;
        foreach (Voice voice in _voices)
        {
            if (!voice.IsLoop || voice.SoundId != id)
            {
                continue;
            }
            if (index >= wanted)
            {
                voice.Stop();
                continue;
            }
            ((AudioStreamPlayer2D)voice.Node).Position = places[index++];
        }
        for (; index < wanted; index++)
        {
            Start(id, sound, places[index]).IsLoop = true;
        }
    }

    /// <summary>Ends every sound except music. Call when a match closes.</summary>
    public void StopSounds()
    {
        foreach (Voice voice in _voices)
        {
            voice.Stop();
        }
        _announcements.Clear();
        _announcer?.Stop();
    }

    /// <summary>Fades over to another piece. Asking for the one that is playing does nothing.</summary>
    public void PlayMusic(string id)
    {
        if (id == CurrentMusic)
        {
            return;
        }
        StopMusic();
        if (!_sounds.TryGetValue(id, out SoundDef? sound))
        {
            GD.PushWarning($"Unknown music: {id}");
            return;
        }
        CurrentMusic = id;
        _music = new AudioStreamPlayer { Bus = sound.Bus, Stream = sound.Streams[0], VolumeDb = Silent };
        AddChild(_music);
        _music.Play();
        CreateTween().TweenProperty(_music, "volume_db", sound.VolumeDb, MusicFadeSeconds)
            .SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
    }

    public void StopMusic()
    {
        CurrentMusic = "";
        if (_music is null)
        {
            return;
        }
        AudioStreamPlayer old = _music;
        _music = null;
        Tween fade = CreateTween();
        fade.TweenProperty(old, "volume_db", Silent, MusicFadeSeconds)
            .SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.In);
        fade.TweenCallback(Callable.From(old.QueueFree));
    }

    public override void _Process(double delta)
    {
        if (_announcements.Count > 0 && _announcer is not { Playing: true })
        {
            string id = _announcements.Dequeue();
            SoundDef sound = Find(id)!;
            if (_announcer is null)
            {
                _announcer = new AudioStreamPlayer { Bus = sound.Bus };
                AddChild(_announcer);
            }
            _announcer.Stream = Pick(sound);
            _announcer.VolumeDb = sound.VolumeDb;
            _announcer.Play();
        }
    }

    private SoundDef? Find(string id)
    {
        const string voice = "voice_";
        return VoiceFaction != "" && id.StartsWith(voice, StringComparison.Ordinal)
            && _sounds.TryGetValue($"{voice}{VoiceFaction}_{id[voice.Length..]}", out SoundDef? own)
            ? own : _sounds.GetValueOrDefault(id);
    }

    /// <summary>Announcer lines wait for each other instead of talking at the same time.</summary>
    private void Announce(string id)
    {
        const int longestQueue = 3;
        ulong now = Time.GetTicksMsec();
        ulong pause = (ulong)Math.Max(_sounds[id].CooldownMs, 1000);
        if (_announcements.Count >= longestQueue || _announcements.Contains(id)
            || (_lastStart.TryGetValue(id, out ulong last) && now - last < pause))
        {
            return;
        }
        _lastStart[id] = now;
        _announcements.Enqueue(id);
    }

    /// <summary>Unit replies follow a click, so they must not wait for the announcer.</summary>
    private static bool IsUnitLine(string id) =>
        id.EndsWith("_select", StringComparison.Ordinal) || id.EndsWith("_move", StringComparison.Ordinal)
        || id is "voice_infantry_attack" or "voice_vehicle_attack" or "voice_engineer_attack" or "voice_harvester_harvest";

    private Voice Start(string id, SoundDef sound, Vector2? place)
    {
        Voice voice = FreeVoice(place.HasValue);
        voice.SoundId = id;
        voice.IsLoop = false;
        float pitch = 1 + (float)GD.RandRange(-sound.PitchJitter, sound.PitchJitter);
        if (voice.Node is AudioStreamPlayer2D positional)
        {
            positional.Bus = sound.Bus;
            positional.Stream = Pick(sound);
            positional.VolumeDb = sound.VolumeDb;
            positional.PitchScale = pitch;
            positional.Position = place!.Value;
            positional.Play();
        }
        else
        {
            var player = (AudioStreamPlayer)voice.Node;
            player.Bus = sound.Bus;
            player.Stream = Pick(sound);
            player.VolumeDb = sound.VolumeDb;
            player.PitchScale = pitch;
            player.Play();
        }
        return voice;
    }

    private Voice FreeVoice(bool positional)
    {
        foreach (Voice voice in _voices)
        {
            if (voice.Node is AudioStreamPlayer2D == positional && !voice.Playing)
            {
                return voice;
            }
        }
        Node node = positional
            ? new AudioStreamPlayer2D { MaxDistance = HearingDistance, Attenuation = 1.4f, PanningStrength = 0.7f }
            : new AudioStreamPlayer();
        AddChild(node);
        var added = new Voice { Node = node };
        _voices.Add(added);
        return added;
    }

    private static AudioStream Pick(SoundDef sound) => sound.Streams[GD.RandRange(0, sound.Streams.Length - 1)];

    private float DistanceToCamera(Vector2 place)
    {
        Camera2D? camera = GetViewport().GetCamera2D();
        return camera is null ? 0 : camera.GetScreenCenterPosition().DistanceTo(place);
    }
}
