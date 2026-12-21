using System.Text.Json;
using Godot;
using Sandbreaker.Game.App;

namespace Sandbreaker.Game.Audio;

/// <summary>One entry in game/audio/audio.json.</summary>
public sealed record SoundDef(
    IReadOnlyList<string> Files, string Bus, float VolumeDb, float PitchJitter,
    int MaxInstances, int CooldownMs, bool Positional, bool Loop)
{
    private AudioStream[]? _streams;

    /// <summary>The takes of this sound, loaded the first time it is needed.</summary>
    public AudioStream[] Streams => _streams ??= [.. Files.Select(LoadStream)];

    private AudioStream LoadStream(string file)
    {
        var stream = ResourceLoader.Load<AudioStream>($"res://audio/{file}");
        if (stream is AudioStreamOggVorbis ogg)
        {
            ogg.Loop = Loop;
        }
        return stream;
    }
}

public static class SoundLibrary
{
    private sealed record SoundFile(int FormatVersion, Dictionary<string, SoundDef> Sounds);

    public static Dictionary<string, SoundDef> Load() => JsonSerializer.Deserialize<SoundFile>(
        GameContent.ReadText("res://audio/audio.json"),
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })!.Sounds;
}
