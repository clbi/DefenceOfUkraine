using Godot;
using Sandbreaker.Game.Match;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>
/// The ground, crystals and fog of the minimap. It uses the pictures of the real ground and, like the
/// real ground, a shader that rounds off the corners of the tiles.
/// </summary>
internal partial class MinimapTerrain : ColorRect
{
    private const string Code = """
        shader_type canvas_item;
        uniform sampler2D ground : repeat_disable, filter_nearest; // red rock, green dunes, blue mountain, alpha foundation
        uniform sampler2D state : repeat_disable, filter_nearest; // red visible, green explored, blue crystal, alpha rich crystal
        uniform sampler2D sand : repeat_enable, filter_linear_mipmap;
        uniform sampler2D dunes : repeat_enable, filter_linear_mipmap;
        uniform sampler2D rock : repeat_enable, filter_linear_mipmap;
        uniform sampler2D mountain : repeat_enable, filter_linear_mipmap;
        uniform sampler2D wobble : repeat_enable, filter_linear_mipmap;
        uniform vec2 map_tiles;
        uniform sampler2D scenery : repeat_disable, filter_nearest; // red water, green bridge, blue forest, alpha town
        uniform bool has_scenery = false;
        uniform vec3 crystal = vec3(0.66, 0.40, 0.86);
        uniform vec3 rich = vec3(0.38, 0.84, 0.86);
        uniform float relief = 1.0;

        const vec2 SUN = vec2(0.93, 0.37);

        // Smooth curves through 3x3 tiles
        void gather(vec2 at, out vec4 kind, out vec4 slope_x, out vec4 slope_y, out vec4 seen, out vec4 wild) {
            wild = vec4(0.0);
            ivec2 middle = ivec2(floor(at));
            vec2 f = at - floor(at) - 0.5;
            vec3 wx = vec3(0.5 * (0.5 - f.x) * (0.5 - f.x), 0.75 - f.x * f.x, 0.5 * (0.5 + f.x) * (0.5 + f.x));
            vec3 wy = vec3(0.5 * (0.5 - f.y) * (0.5 - f.y), 0.75 - f.y * f.y, 0.5 * (0.5 + f.y) * (0.5 + f.y));
            vec3 dx = vec3(f.x - 0.5, -2.0 * f.x, f.x + 0.5);
            vec3 dy = vec3(f.y - 0.5, -2.0 * f.y, f.y + 0.5);
            kind = vec4(0.0);
            slope_x = vec4(0.0);
            slope_y = vec4(0.0);
            seen = vec4(0.0);
            ivec2 last = textureSize(ground, 0) - 1;
            for (int j = 0; j < 3; j++) {
                for (int i = 0; i < 3; i++) {
                    ivec2 spot = clamp(middle + ivec2(i, j) - 1, ivec2(0), last);
                    vec4 here = texelFetch(ground, spot, 0);
                    kind += here * wx[i] * wy[j];
                    slope_x += here * dx[i] * wy[j];
                    slope_y += here * wx[i] * dy[j];
                    seen += texelFetch(state, spot, 0) * wx[i] * wy[j];
                    wild += has_scenery ? texelFetch(scenery, spot, 0) * wx[i] * wy[j] : vec4(0.0);
                }
            }
        }

        // Lays a raised kind of ground over what is there, with a lit and a shaded side.
        vec3 raise(vec3 below, vec3 top, float share, vec2 slope) {
            float light = dot(slope, SUN);
            below *= 1.0 - smoothstep(0.05, 0.5, share) * clamp(0.35 - light, 0.0, 1.0) * 0.7;
            top *= 1.0 + clamp(light, -0.6, 0.9) * 0.9;
            return mix(below, top, smoothstep(0.38, 0.62, share));
        }

        // Crystals at uneven places, each with a bright side toward the sun and dark gaps around it
        float shards(vec2 at) {
            float nearest = 9.0, bright = 0.0;
            for (int j = -1; j <= 1; j++) {
                for (int i = -1; i <= 1; i++) {
                    vec2 spot = floor(at) + vec2(float(i), float(j));
                    vec2 chance = fract(sin(vec2(dot(spot, vec2(127.1, 311.7)), dot(spot, vec2(269.5, 183.3)))) * 4375.85);
                    vec2 away = at - spot - 0.2 - 0.6 * chance;
                    float far = length(away);
                    if (far < nearest) {
                        nearest = far;
                        bright = 0.90 + 0.35 * chance.x - 0.8 * dot(away, SUN);
                    }
                }
            }
            return bright * (1.0 - 0.55 * smoothstep(0.3, 0.75, nearest));
        }

        void fragment() {
            vec2 tile = UV * map_tiles;
            vec3 bend = texture(wobble, tile / 16.0).rgb - 0.5;
            vec3 broad = texture(wobble, tile / 70.0 + 0.37).rgb - 0.5;
            vec4 kind, slope_x, slope_y, seen, wild;
            gather(tile + bend.rg * 1.3, kind, slope_x, slope_y, seen, wild);

            // Larger than on the real ground, so that the grain can still be seen
            vec2 uv = tile / 44.0;
            vec3 color = mix(texture(sand, uv).rgb, texture(dunes, uv).rgb * vec3(1.08, 1.04, 0.98), smoothstep(0.2, 0.8, kind.g));
            color *= 1.12 + broad.b * 0.5;
            color = raise(color, texture(rock, uv).rgb * 1.08, kind.r, vec2(slope_x.r, slope_y.r) * relief);
            color = raise(color, texture(mountain, uv).rgb * 0.95, kind.b, vec2(slope_x.b, slope_y.b));
            if (has_scenery) {
                vec3 wet = vec3(0.13, 0.23, 0.27) * (1.0 + broad.b * 0.6);
                color = mix(color, wet, smoothstep(0.40, 0.56, wild.r));
                color = mix(color, vec3(0.13, 0.18, 0.09) * shards(tile / 1.1), smoothstep(0.35, 0.6, wild.b));
                vec2 street = abs(fract(tile / 2.6) - 0.5);
                color = mix(color, vec3(0.44, 0.38, 0.34) * (max(street.x, street.y) > 0.36 ? 0.45 : 1.0), smoothstep(0.4, 0.55, wild.a));
                ivec2 here = clamp(ivec2(floor(tile)), ivec2(0), textureSize(scenery, 0) - 1);
                color = mix(color, vec3(0.58, 0.57, 0.53), texelFetch(scenery, here, 0).g);
            }
            color = mix(color, vec3(0.46, 0.45, 0.43), smoothstep(0.3, 0.6, kind.a) * 0.8);

            float glint = shards(tile / 1.3);
            color += (crystal * seen.b + rich * seen.a) * 0.12;
            color = mix(color, crystal * glint, smoothstep(0.32, 0.62, seen.b));
            color = mix(color, rich * glint, smoothstep(0.32, 0.62, seen.a));

            float visible = smoothstep(0.15, 0.85, seen.r);
            float explored = smoothstep(0.2, 0.8, seen.g);
            color = mix(color * vec3(0.42, 0.41, 0.46), color, visible);
            color = mix(vec3(0.045, 0.036, 0.034) * (1.0 + broad.r), color, explored);
            COLOR = vec4(color, 1.0);
        }
        """;

    private static Shader? _shader;
    private readonly Hud _hud;
    private readonly byte[] _ground;
    private readonly byte[] _state;
    private readonly Image _groundImage;
    private readonly Image _stateImage;
    private readonly ImageTexture _groundTexture;
    private readonly ImageTexture _stateTexture;

    public MinimapTerrain(Hud hud)
    {
        _hud = hud;
        World world = hud.World;
        MouseFilter = MouseFilterEnum.Ignore;
        _ground = new byte[world.CellCount * 4];
        _state = new byte[world.CellCount * 4];
        byte[] scenery = new byte[world.CellCount * 4];
        for (int cell = 0; cell < world.CellCount; cell++)
        {
            Terrain kind = world.Terrain[cell];
            _ground[cell * 4] = Full(kind is Terrain.Rock or Terrain.Mountain);
            _ground[cell * 4 + 1] = Full(kind == Terrain.Dunes);
            _ground[cell * 4 + 2] = Full(kind == Terrain.Mountain);
            scenery[cell * 4] = Full(kind is Terrain.Water or Terrain.Bridge);
            scenery[cell * 4 + 1] = Full(kind is Terrain.Bridge or Terrain.Road);
            scenery[cell * 4 + 2] = Full(kind == Terrain.Forest);
            scenery[cell * 4 + 3] = Full(kind == Terrain.Town);
        }
        _groundImage = Image.CreateFromData(world.Width, world.Height, false, Image.Format.Rgba8, _ground);
        _stateImage = Image.CreateFromData(world.Width, world.Height, false, Image.Format.Rgba8, _state);
        _groundTexture = ImageTexture.CreateFromImage(_groundImage);
        _stateTexture = ImageTexture.CreateFromImage(_stateImage);

        _shader ??= new Shader { Code = Code };
        var material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("ground", _groundTexture);
        material.SetShaderParameter("state", _stateTexture);
        material.SetShaderParameter("map_tiles", new Vector2(world.Width, world.Height));
        foreach (string picture in new[] { "sand", "dunes", "rock", "mountain", "wobble" })
        {
            material.SetShaderParameter(picture, ArtLibrary.TerrainTexture(picture));
        }
        if (!App.App.Instance.Edition.InDesert)
        {
            Image wild = Image.CreateFromData(world.Width, world.Height, false, Image.Format.Rgba8, scenery);
            material.SetShaderParameter("scenery", ImageTexture.CreateFromImage(wild));
            material.SetShaderParameter("has_scenery", true);
            material.SetShaderParameter("relief", 0);
            material.SetShaderParameter("crystal", new Vector3(0.80f, 0.63f, 0.27f)); // Wheat
            material.SetShaderParameter("rich", new Vector3(0.93f, 0.62f, 0.10f)); // Sunflowers
        }
        Material = material;
    }

    /// <summary>Shows the current crystals, foundations and sight.</summary>
    public void Refresh()
    {
        World world = _hud.World;
        PlayerView? view = _hud.Seat >= 0 ? _hud.Sim.View(_hud.Seat) : null;
        bool groundChanged = false;
        for (int cell = 0; cell < world.CellCount; cell++)
        {
            bool explored = view is null || view.IsExplored(cell);
            bool crystal = _hud.Sim.IsCrystal(cell);
            bool rich = world.Terrain[cell] == Terrain.RichCrystal;
            _state[cell * 4] = Full(view is null || view.IsVisible(cell));
            _state[cell * 4 + 1] = Full(explored);
            _state[cell * 4 + 2] = Full(crystal && !rich);
            _state[cell * 4 + 3] = Full(crystal && rich);

            byte foundation = Full(explored && world.Foundation[cell] != 0);
            groundChanged |= _ground[cell * 4 + 3] != foundation;
            _ground[cell * 4 + 3] = foundation;
        }
        Upload(_stateImage, _stateTexture, _state);
        if (groundChanged)
        {
            Upload(_groundImage, _groundTexture, _ground);
        }

        void Upload(Image image, ImageTexture texture, byte[] pixels)
        {
            image.SetData(world.Width, world.Height, false, Image.Format.Rgba8, pixels);
            texture.Update(image);
        }
    }

    private static byte Full(bool there) => there ? byte.MaxValue : (byte)0;
}
