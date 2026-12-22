using Godot;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>
/// Large soft light and dark areas over the ground, with cloud shadows and sand that drifts in the
/// wind. Hides that the ground tiles repeat.
/// </summary>
public partial class GroundShade : ColorRect
{
    private const string Code = """
        shader_type canvas_item;
        render_mode blend_premul_alpha;
        uniform sampler2D noise : repeat_enable, filter_linear;
        uniform sampler2D sand : repeat_disable, filter_linear;
        uniform vec2 map_size;
        uniform float shade = 1.0;
        uniform float wind = 1.0;
        uniform float seconds;
        uniform vec3 tint = vec3(0.30, 0.12, 0.06);
        varying vec2 place;

        void vertex() {
            place = UV * map_size;
        }

        void fragment() {
            float patches = texture(noise, place / 1900.0).r * 0.6 + texture(noise, place / 610.0 + 0.3).r * 0.4;
            float clouds = texture(noise, place / 2600.0 - vec2(seconds * 0.006, seconds * 0.002)).r;
            float dark = smoothstep(0.3, 0.8, patches) * 0.24 + smoothstep(0.5, 0.85, clouds) * 0.08;

            vec2 flow = vec2(place.x * 0.0011 - seconds * 0.075, place.y * 0.0062 + sin(place.x * 0.004) * 0.12);
            float streaks = texture(noise, flow).r * texture(noise, flow * vec2(2.3, 1.7) + vec2(-seconds * 0.05, 0.4)).r;
            float gusts = smoothstep(0.42, 0.7, texture(noise, place / 1500.0 - vec2(seconds * 0.03, 0.0)).r);
            float drift = smoothstep(0.22, 0.5, streaks) * gusts * texture(sand, UV).r * wind;

            float cover = clamp(dark * shade + drift * 0.22, 0.0, 1.0);
            vec3 light = tint * dark * shade + vec3(0.98, 0.80, 0.54) * drift * 0.22;
            COLOR = vec4(light, cover);
        }
        """;

    private static Shader? _shader;
    private static Texture2D? _noise;
    private readonly ShaderMaterial _material;
    private float _time;

    /// <param name="shade">Strength of the light and dark areas.</param>
    /// <param name="wind">Strength of the drifting sand.</param>
    public GroundShade(World world, float shade, float wind)
    {
        _shader ??= new Shader { Code = Code };
        _noise ??= SeamlessNoise();
        Size = new Vector2(world.Width, world.Height) * TerrainView.TilePixels;
        MouseFilter = MouseFilterEnum.Ignore;
        _material = new ShaderMaterial { Shader = _shader };
        _material.SetShaderParameter("noise", _noise);
        _material.SetShaderParameter("sand", SandMask(world));
        _material.SetShaderParameter("map_size", Size);
        _material.SetShaderParameter("shade", shade);
        _material.SetShaderParameter("wind", wind);
        if (!App.App.Instance.Edition.InDesert)
        {
            _material.SetShaderParameter("tint", new Vector3(0.05f, 0.07f, 0.10f));
        }
        Material = _material;
    }

    public void Advance(double delta)
    {
        _time += (float)delta;
        _material.SetShaderParameter("seconds", _time);
    }

    /// <summary>Noise that can be repeated without a visible edge, shared with the fog.</summary>
    public static Texture2D SeamlessNoise()
    {
        var noise = new FastNoiseLite { Seed = 4, Frequency = 0.014f, FractalOctaves = 3 };
        return ImageTexture.CreateFromImage(noise.GetSeamlessImage(256, 256));
    }

    /// <summary>One pixel per tile, white where sand can blow.</summary>
    private static ImageTexture SandMask(World world)
    {
        var pixels = new byte[world.CellCount];
        for (int cell = 0; cell < pixels.Length; cell++)
        {
            pixels[cell] = world.Terrain[cell] switch
            {
                Terrain.Rock => 60,
                Terrain.Mountain => 0,
                _ => 255,
            };
        }
        return ImageTexture.CreateFromImage(Image.CreateFromData(world.Width, world.Height, false, Image.Format.R8, pixels));
    }
}
