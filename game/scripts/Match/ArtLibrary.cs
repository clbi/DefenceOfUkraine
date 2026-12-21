using System.Text.Json;
using Godot;
using Sandbreaker.Game.App;

namespace Sandbreaker.Game.Match;

/// <summary>A picture, or a sheet with frames from left to right, inside the shared atlas.</summary>
public sealed class Sprite
{
    public required Vector2 Origin { get; init; }
    public required Vector2 Size { get; init; }
    public int Frames { get; init; } = 1;
    public float Fps { get; init; }
    public bool Loop { get; init; }

    /// <summary>Same picture with only the parts that take the player color.</summary>
    public Sprite? Team { get; init; }

    /// <summary>A turret or radar dish on top of this sprite.</summary>
    public Sprite? Top { get; init; }

    /// <summary>For a <see cref="Top"/>: its center relative to the center of the body.</summary>
    public Vector2 Pivot { get; init; }
    public float DegreesPerSecond { get; init; }

    /// <summary>For the Maw's bite: the frame where the unit is gone.</summary>
    public int SwallowFrame { get; init; }

    public float Duration => Fps > 0 ? Frames / Fps : 0;

    /// <summary>Frame to show after some seconds. One-shot sheets stop at the last frame.</summary>
    public int FrameAt(float seconds)
    {
        int frame = (int)(seconds * Fps);
        return Loop ? frame % Frames : Math.Min(frame, Frames - 1);
    }
}

/// <summary>How a weapon looks. Each part may be missing.</summary>
public sealed record WeaponLook(Sprite? Projectile, Sprite? Muzzle, Sprite? Impact);

public sealed record CursorLook(Texture2D Image, Vector2 Hotspot);

/// <summary>
/// Everything in game/assets/art/art_manifest.json. The moving things are packed into one texture
/// so that a whole layer can be drawn in one go. Loaded once and kept.
/// </summary>
public sealed class ArtLibrary
{
    private const string Folder = "res://assets/art/";
    private const int AtlasWidth = 2048;
    private const int AtlasHeight = 2048;
    private static ArtLibrary? _instance;

    private readonly Image _atlasImage = Image.CreateEmpty(AtlasWidth, AtlasHeight, false, Image.Format.Rgba8);
    private Vector2I _pen;
    private int _shelfHeight;

    public static ArtLibrary Instance => _instance ??= new ArtLibrary();

    public Texture2D Atlas { get; }

    /// <summary>A small white area for plain rectangles.</summary>
    public Sprite White { get; }
    public SoftSprites Soft { get; }
    public IReadOnlyDictionary<string, Sprite> Units { get; }
    public IReadOnlyDictionary<string, Sprite> Buildings { get; }
    public IReadOnlyDictionary<string, Sprite> Effects { get; }
    public IReadOnlyDictionary<string, Sprite> Markers { get; }
    public IReadOnlyDictionary<string, WeaponLook> Weapons { get; }
    public IReadOnlyDictionary<string, CursorLook> Cursors { get; }
    public Sprite BeastRipple { get; }
    public Sprite BeastWarning { get; }
    public Sprite BeastBite { get; }
    public IReadOnlyList<Color> PlayerColors { get; }
    public IReadOnlyList<Sprite> PlayerSymbols { get; }

    private ArtLibrary()
    {
        using JsonDocument document = JsonDocument.Parse(GameContent.ReadText(Folder + "art_manifest.json"));
        JsonElement root = document.RootElement;

        Image white = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8);
        white.Fill(Colors.White);
        White = new Sprite { Origin = Pack(white) + new Vector2(1, 1), Size = new Vector2(2, 2) };

        Soft = new SoftSprites(Pack);
        Units = LoadAll(root.GetProperty("units"));
        Buildings = LoadAll(root.GetProperty("buildings"));
        Effects = LoadAll(root.GetProperty("effects"));
        Dictionary<string, Sprite> beast = LoadAll(root.GetProperty("sand_beast"));
        BeastRipple = beast["sand_beast_ripple"];
        BeastWarning = beast["sand_beast_warning"];
        BeastBite = beast["sand_beast_bite"];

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

        Weapons = root.GetProperty("weaponEffects").EnumerateObject().ToDictionary(
            entry => entry.Name,
            entry => new WeaponLook(
                EffectNamed(entry.Value, "projectile"), EffectNamed(entry.Value, "muzzle"), EffectNamed(entry.Value, "impact")));

        Atlas = ImageTexture.CreateFromImage(_atlasImage);
    }

    public Color PlayerColor(int color) => PlayerColors[color % PlayerColors.Count];

    /// <summary>Picture for a terrain layer, used by the tile map.</summary>
    public static Texture2D TerrainTexture(string id) => ResourceLoader.Load<Texture2D>($"{Folder}terrain/{id}.png");

    private Sprite? EffectNamed(JsonElement weapon, string part) =>
        weapon.GetProperty(part).GetString() is { } id ? Effects[id] : null;

    private Dictionary<string, Sprite> LoadAll(JsonElement group) =>
        group.EnumerateObject().ToDictionary(entry => entry.Name, entry => LoadSprite(entry.Value));

    private Sprite LoadSprite(JsonElement entry)
    {
        Image image = LoadImage(entry.GetProperty("image").GetString()!);
        Vector2 size = Vector(entry, "frameSize");
        JsonElement top = default;
        bool hasTop = entry.TryGetProperty("turret", out top) || entry.TryGetProperty("spinner", out top);
        return new Sprite
        {
            Origin = Pack(image),
            Size = size,
            Frames = Math.Max(1, image.GetWidth() / (int)size.X),
            Fps = Number(entry, "fps"),
            Loop = entry.TryGetProperty("loop", out JsonElement loop) && loop.GetBoolean(),
            Team = entry.TryGetProperty("team", out JsonElement team)
                ? new Sprite { Origin = Pack(LoadImage(team.GetString()!)), Size = size } : null,
            Top = hasTop ? LoadSprite(top) : null,
            Pivot = Vector(entry, "pivot"),
            DegreesPerSecond = Number(entry, "degreesPerSecond"),
            SwallowFrame = (int)Number(entry, "swallowFrame"),
        };
    }

    private Sprite LoadPicture(string path)
    {
        Image image = LoadImage(path);
        return new Sprite { Origin = Pack(image), Size = image.GetSize() };
    }

    private static Image LoadImage(string path)
    {
        // Without a display there are no textures to read back. Nothing is drawn then either.
        Image? image = ResourceLoader.Load<Texture2D>(Folder + path).GetImage();
        if (image is null || image.IsEmpty())
        {
            return Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        }
        if (image.IsCompressed())
        {
            image.Decompress();
        }
        image.Convert(Image.Format.Rgba8);
        return image;
    }

    /// <summary>Copies a picture to the next free place in the atlas.</summary>
    private Vector2 Pack(Image image)
    {
        const int gap = 2;
        Vector2I size = image.GetSize();
        if (_pen.X + size.X > AtlasWidth)
        {
            _pen = new Vector2I(0, _pen.Y + _shelfHeight + gap);
            _shelfHeight = 0;
        }
        Vector2I place = _pen;
        if (place.Y + size.Y > AtlasHeight || size.X > AtlasWidth)
        {
            throw new InvalidDataException("The art does not fit in the atlas. Raise the size in ArtLibrary.");
        }
        _atlasImage.BlitRect(image, new Rect2I(Vector2I.Zero, size), place);
        _pen.X += size.X + gap;
        _shelfHeight = Math.Max(_shelfHeight, size.Y);
        return place;
    }

    private static Vector2 Vector(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out JsonElement pair) ? new Vector2(pair[0].GetSingle(), pair[1].GetSingle()) : Vector2.Zero;

    private static float Number(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out JsonElement number) ? number.GetSingle() : 0;
}
