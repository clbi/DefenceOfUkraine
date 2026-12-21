using Godot;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>
/// Darkens what the player does not see now and hides what was never explored. The edges are soft
/// and move smoothly although the simulation only knows whole tiles.
/// </summary>
public partial class FogView : ColorRect
{
    private const float ChangePerSecond = 5;
    private const string Code = """
        shader_type canvas_item;
        uniform sampler2D vision : repeat_disable, filter_linear;
        uniform sampler2D noise : repeat_enable, filter_linear;
        uniform vec2 map_tiles;
        uniform float seconds;

        void fragment() {
            vec2 tile = UV * map_tiles;
            vec2 wave = vec2(texture(noise, tile / 23.0).r, texture(noise, tile / 23.0 + 0.5).r) - 0.5;
            vec2 center = tile + wave * 1.6;
            vec2 seen = vec2(0.0);
            for (int y = -1; y <= 1; y++) {
                for (int x = -1; x <= 1; x++) {
                    float weight = (x == 0 ? 0.5 : 0.25) * (y == 0 ? 0.5 : 0.25);
                    seen += texture(vision, (center + vec2(float(x), float(y)) * 0.9) / map_tiles).rg * weight;
                }
            }
            float visible = smoothstep(0.2, 0.85, seen.r);
            float explored = smoothstep(0.25, 0.8, seen.g);
            float haze = texture(noise, tile / 31.0 + vec2(seconds * 0.008, 0.0)).r;
            float fog = (1.0 - visible) * (0.46 + 0.12 * haze);
            float cover = max(fog, 1.0 - explored);
            vec3 fog_color = mix(vec3(0.07, 0.06, 0.10), vec3(0.03, 0.025, 0.03), 1.0 - explored);
            COLOR = vec4(fog_color, cover);
        }
        """;

    private static Shader? _shader;
    private static Texture2D? _noise;
    private readonly World _world;
    private readonly Sight _sight;
    private readonly ShaderMaterial _material;
    private readonly float[] _shown;
    private readonly byte[] _pixels;
    private readonly Image _image;
    private readonly ImageTexture _texture;
    private float _time;
    private int _seat = int.MinValue;

    public FogView(World world, Sight sight)
    {
        _world = world;
        _sight = sight;
        _shader ??= new Shader { Code = Code };
        _noise ??= GroundShade.SeamlessNoise();
        _shown = new float[world.CellCount * 2];
        _pixels = new byte[world.CellCount * 2];
        _image = Image.CreateFromData(world.Width, world.Height, false, Image.Format.Rg8, _pixels);
        _texture = ImageTexture.CreateFromImage(_image);
        Size = new Vector2(world.Width, world.Height) * TerrainView.TilePixels;
        MouseFilter = MouseFilterEnum.Ignore;
        _material = new ShaderMaterial { Shader = _shader };
        _material.SetShaderParameter("vision", _texture);
        _material.SetShaderParameter("noise", _noise);
        _material.SetShaderParameter("map_tiles", new Vector2(world.Width, world.Height));
        Material = _material;
    }

    public void Advance(float delta)
    {
        Visible = !_sight.SeesAll;
        if (_sight.SeesAll)
        {
            return;
        }
        // Another player's sight shows at once. After that it changes gradually.
        float step = _seat == _sight.Seat ? ChangePerSecond * delta : 1;
        _seat = _sight.Seat;
        _time += delta;
        _material.SetShaderParameter("seconds", _time);

        byte[] vision = _world.Players[_seat].Vision;
        bool changed = false;
        for (int cell = 0; cell < vision.Length; cell++)
        {
            changed |= Approach(cell * 2, vision[cell] == Player.Visible ? 1 : 0, step);
            changed |= Approach(cell * 2 + 1, vision[cell] == Player.Unexplored ? 0 : 1, step);
        }
        if (changed)
        {
            _image.SetData(_world.Width, _world.Height, false, Image.Format.Rg8, _pixels);
            _texture.Update(_image);
        }
    }

    private bool Approach(int index, float target, float step)
    {
        float shown = _shown[index];
        if (shown == target)
        {
            return false;
        }
        shown = target > shown ? Math.Min(target, shown + step) : Math.Max(target, shown - step);
        _shown[index] = shown;
        _pixels[index] = (byte)(shown * 255);
        return true;
    }
}
