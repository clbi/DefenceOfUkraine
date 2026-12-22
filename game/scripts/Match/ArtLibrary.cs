using System.Text.Json;
using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Game.Match;

/// <summary>
/// A picture or a sheet of cells inside the shared atlas. Without <see cref="Directions"/> every
/// cell is a frame and the picture is rotated. With it, each column is a drawn direction and
/// each row a frame.
/// </summary>
public sealed class Sprite
{
    /// <summary>All cells, row by row from the top. Empty when there is no display to draw on.</summary>
    public required AtlasCell[] Cells { get; init; }

    /// <summary>Size of one cell in picture pixels.</summary>
    public required Vector2 Size { get; init; }
    public int Frames { get; init; } = 1;
    public float Fps { get; init; }
    public bool Loop { get; init; }

    /// <summary>Drawn directions, starting in the east and going clockwise, or 0.</summary>
    public int Directions { get; init; }

    /// <summary>World pixels per picture pixel.</summary>
    public float Scale { get; init; } = 1;

    /// <summary>From the middle of the cell to the point that stands on the ground, in picture pixels.</summary>
    public Vector2 AnchorOffset { get; init; }

    /// <summary>Same cells with only the parts that take the player color.</summary>
    public Sprite? Team { get; init; }

    /// <summary>Same cells with the shadow on the ground.</summary>
    public Sprite? Shadow { get; init; }

    /// <summary>Same cells with only the lamps and engines that shine.</summary>
    public Sprite? Glow { get; init; }

    /// <summary>A turret or radar dish on top of this sprite.</summary>
    public Sprite? Top { get; init; }

    /// <summary>For a <see cref="Top"/>: its place relative to the body, in world pixels.</summary>
    public Vector2 Pivot { get; init; }

    /// <summary>For a <see cref="Top"/>: its place for each drawn direction of the body.</summary>
    public IReadOnlyList<Vector2> Pivots { get; init; } = [];
    public float DegreesPerSecond { get; init; }

    /// <summary>Half the length of the thing in the picture in world pixels, or 0 when unknown.</summary>
    public float Radius { get; init; }

    /// <summary>For the Maw's bite: the frame where the unit is gone.</summary>
    public int SwallowFrame { get; init; }

    /// <summary>How far the picture reaches above the point on the ground, in world pixels.</summary>
    public float Height => Cells.Length == 0 ? 0 : (Cells[0].Size.Y / 2 - Cells[0].Offset.Y + AnchorOffset.Y) * Scale;

    public float Duration => Fps > 0 ? Frames / Fps : 0;

    /// <summary>Frame to show after some seconds. One-shot sheets stop at the last frame.</summary>
    public int FrameAt(float seconds)
    {
        int frame = (int)(seconds * Fps);
        return Loop ? frame % Frames : Math.Min(frame, Frames - 1);
    }

    /// <summary>The drawn direction closest to an angle in radians.</summary>
    public int DirectionOf(float angle) => Mathf.PosMod(Mathf.RoundToInt(angle / MathF.Tau * Directions), Directions);

    /// <summary>Place of this sprite on a body that faces an angle.</summary>
    public Vector2 PivotOn(Sprite body, float angle) =>
        body.Directions > 0 && Pivots.Count == body.Directions ? Pivots[body.DirectionOf(angle)] : Pivot.Rotated(angle);
}

/// <summary>How a weapon looks. Each part may be missing.</summary>
public sealed record WeaponLook(Sprite? Projectile, Sprite? Muzzle, Sprite? Impact);

public sealed record CursorLook(Texture2D Image, Vector2 Hotspot);

/// <summary>
/// Everything in the art manifest that the chosen game uses. The moving things are packed into one texture
/// so that a whole layer can be drawn in one go. Loaded once and kept until another game is chosen.
/// </summary>
public sealed class ArtLibrary
{
    private const string Folder = "res://assets/art/";
    private static ArtLibrary? _instance;

    private readonly AtlasPacker _packer = new();

    public static ArtLibrary Instance => _instance ??= new ArtLibrary();

    /// <summary>The next use loads the art of the chosen game.</summary>
    public static void Unload() => _instance = null;

    /// <summary>All sprites in one texture, with the color already multiplied by the alpha.</summary>
    public Texture2D Atlas { get; }

    /// <summary>How sprites are scaled: sharp pixels, or smooth for art drawn at a higher density.</summary>
    public CanvasItem.TextureFilterEnum Filter { get; }

    /// <summary>A place in the atlas that is white, for plain rectangles.</summary>
    public Vector2 White { get; }
    public SoftSprites Soft { get; }
    public IReadOnlyDictionary<string, Sprite> Units { get; }
    public IReadOnlyDictionary<string, Sprite> Buildings { get; }
    public IReadOnlyDictionary<string, Sprite> Effects { get; }
    public IReadOnlyDictionary<string, Sprite> Markers { get; }
    public IReadOnlyDictionary<string, WeaponLook> Weapons { get; }
    public IReadOnlyDictionary<string, CursorLook> Cursors { get; }
    /// <summary>The bank in front of a trench, which hides the legs of the soldiers in it. One cell per set of neighbors.</summary>
    public Sprite? TrenchFront { get; }
    public Sprite BeastRipple { get; }
    public Sprite BeastWarning { get; }
    public Sprite BeastBite { get; }
    public IReadOnlyList<Color> PlayerColors { get; }
    public IReadOnlyList<Sprite> PlayerSymbols { get; }

    private ArtLibrary()
    {
        using JsonDocument document = JsonDocument.Parse(GameContent.ReadText(App.App.Instance.Edition.ArtManifest));
        JsonElement root = document.RootElement;

        Image white = Image.CreateEmpty(8, 8, false, Image.Format.Rgba8);
        white.Fill(Colors.White);
        AtlasCell whiteCell = _packer.Add(white, white.GetSize())[0];

        Soft = new SoftSprites(_packer);
        GameData data = App.App.Instance.Content.Data;
        Units = LoadFor(data.Units, root.GetProperty("units"));
        Buildings = LoadFor(data.Buildings.Where(building => building.Role != BuildingRole.Foundation), root.GetProperty("buildings"));
        Effects = LoadAll(root.GetProperty("effects"));
        Dictionary<string, Sprite> beast = LoadAll(root.GetProperty("sand_beast"));
        BeastRipple = beast["sand_beast_ripple"];
        BeastWarning = beast["sand_beast_warning"];
        BeastBite = beast["sand_beast_bite"];
        TrenchFront = root.GetProperty("terrain").TryGetProperty("trench_front", out JsonElement front) ? LoadSprite(front) : null;

        JsonElement ui = root.GetProperty("ui");
        Markers = LoadAll(ui.GetProperty("markers"));
        Cursors = ui.GetProperty("cursors").EnumerateObject().ToDictionary(
            entry => entry.Name,
            entry => new CursorLook(
                ResourceLoader.Load<Texture2D>(Folder + entry.Value.GetProperty("image").GetString()),
                Vector(entry.Value, "hotspot")));

        var colors = new List<Color>();
        var symbols = new List<Sprite>();
        foreach (JsonElement player in root.GetProperty("players").EnumerateArray())
        {
            colors.Add(new Color(player.GetProperty("color").GetString()!));
            symbols.Add(LoadPicture($"ui/symbols/{player.GetProperty("symbol").GetString()}.png"));
        }
        PlayerColors = colors;
        PlayerSymbols = symbols;

        JsonElement looks = root.GetProperty("weaponEffects");
        Weapons = data.Weapons.ToDictionary(weapon => weapon.Id, weapon =>
        {
            JsonElement look = EntryOf(weapon, looks);
            return new WeaponLook(EffectNamed(look, "projectile"), EffectNamed(look, "muzzle"), EffectNamed(look, "impact"));
        });

        Filter = root.TryGetProperty("filter", out JsonElement filter) && filter.GetString() == "linear"
            ? CanvasItem.TextureFilterEnum.LinearWithMipmaps : CanvasItem.TextureFilterEnum.Nearest;
        Atlas = _packer.Build(Filter != CanvasItem.TextureFilterEnum.Nearest);
        White = whiteCell.Origin + whiteCell.Size / 2;
    }

    public Color PlayerColor(int color) => PlayerColors[color % PlayerColors.Count];

    /// <summary>Picture for a terrain layer, used by the tile map.</summary>
    public static Texture2D TerrainTexture(string id) => ResourceLoader.Load<Texture2D>(App.App.Instance.Edition.ArtPath($"terrain/{id}.png"));

    private Sprite? EffectNamed(JsonElement weapon, string part) =>
        weapon.GetProperty(part).GetString() is { } id ? Effects[id] : null;

    /// <summary>The entry of an item, or of what it stands for while it has no art of its own.</summary>
    private static JsonElement EntryOf(Item item, JsonElement group) =>
        group.TryGetProperty(item.Id, out JsonElement own) ? own : group.GetProperty(item.Kind);

    /// <summary>Loads only what the game uses, since the atlas has a limited size.</summary>
    private Dictionary<string, Sprite> LoadFor(IEnumerable<Item> items, JsonElement group)
    {
        var loaded = new Dictionary<string, Sprite>();
        var result = new Dictionary<string, Sprite>();
        foreach (Item item in items)
        {
            string name = group.TryGetProperty(item.Id, out _) ? item.Id : item.Kind;
            if (!loaded.TryGetValue(name, out Sprite? sprite))
            {
                sprite = loaded[name] = LoadSprite(group.GetProperty(name));
            }
            result[item.Id] = sprite;
        }
        return result;
    }

    private Dictionary<string, Sprite> LoadAll(JsonElement group) =>
        group.EnumerateObject().ToDictionary(entry => entry.Name, entry => LoadSprite(entry.Value));

    private Sprite LoadSprite(JsonElement entry)
    {
        Vector2 size = Vector(entry, "frameSize");
        int directions = (int)Number(entry, "directions");
        float scale = Number(entry, "scale", 1);
        Vector2 anchor = entry.TryGetProperty("anchor", out _) ? Vector(entry, "anchor") - size / 2 : Vector2.Zero;
        JsonElement top = default;
        bool hasTop = entry.TryGetProperty("turret", out top) || entry.TryGetProperty("spinner", out top);
        AtlasCell[] cells = LoadCells(entry.GetProperty("image").GetString()!, size);
        int frames = Math.Max(1, cells.Length / Math.Max(1, directions));
        return new Sprite
        {
            Cells = cells,
            Size = size,
            Frames = frames,
            Fps = Number(entry, "fps"),
            Loop = entry.TryGetProperty("loop", out JsonElement loop) && loop.GetBoolean(),
            Directions = directions,
            Scale = scale,
            AnchorOffset = anchor,
            Team = Layer("team"),
            Shadow = Layer("shadow"),
            Glow = Layer("glow"),
            Top = hasTop ? LoadSprite(top) : null,
            Pivot = Vector(entry, "pivot"),
            Pivots = entry.TryGetProperty("pivots", out JsonElement pivots)
                ? [.. pivots.EnumerateArray().Select(pair => new Vector2(pair[0].GetSingle(), pair[1].GetSingle()))] : [],
            DegreesPerSecond = Number(entry, "degreesPerSecond"),
            Radius = Number(entry, "radius"),
            SwallowFrame = (int)Number(entry, "swallowFrame"),
        };

        Sprite? Layer(string name) => entry.TryGetProperty(name, out JsonElement path)
            ? new Sprite
            {
                Cells = LoadCells(path.GetString()!, size), Size = size, Frames = frames,
                Directions = directions, Scale = scale, AnchorOffset = anchor,
            }
            : null;
    }

    private Sprite LoadPicture(string path)
    {
        using Texture2D picture = ResourceLoader.Load<Texture2D>(Folder + path, null, ResourceLoader.CacheMode.Ignore);
        Vector2 size = picture.GetSize();
        return new Sprite { Cells = LoadCells(path, size), Size = size };
    }

    private AtlasCell[] LoadCells(string path, Vector2 size)
    {
        // Without a display there are no textures to read back. Nothing is drawn then either.
        // Only the atlas is drawn, so the sheet itself does not stay loaded.
        using Texture2D sheet = ResourceLoader.Load<Texture2D>(Folder + path, null, ResourceLoader.CacheMode.Ignore);
        Image? image = sheet.GetImage();
        if (image is null || image.IsEmpty())
        {
            return [];
        }
        if (image.IsCompressed())
        {
            image.Decompress();
        }
        image.Convert(Image.Format.Rgba8);
        return _packer.Add(image, (Vector2I)size);
    }

    private static Vector2 Vector(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out JsonElement pair) ? new Vector2(pair[0].GetSingle(), pair[1].GetSingle()) : Vector2.Zero;

    private static float Number(JsonElement entry, string name, float missing = 0) =>
        entry.TryGetProperty(name, out JsonElement number) ? number.GetSingle() : missing;
}
