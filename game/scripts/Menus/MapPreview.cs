using Godot;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Game.Menus;

/// <summary>A small picture of a map with its start positions. Click a position to choose it.</summary>
public partial class MapPreview : Control
{
    private static readonly Dictionary<Terrain, Color> DesertColors = new()
    {
        [Terrain.Sand] = new Color("a8835a"),
        [Terrain.Rock] = new Color("6a5b51"),
        [Terrain.Dunes] = new Color("b89060"),
        [Terrain.Mountain] = new Color("2e2725"),
        [Terrain.Crystal] = new Color("a45fd8"),
        [Terrain.RichCrystal] = new Color("b4fff2"),
        [Terrain.Water] = new Color("35586b"),
        [Terrain.Bridge] = new Color("b9b2a4"),
        [Terrain.Road] = new Color("8d8a83"),
        [Terrain.Forest] = new Color("24381f"),
        [Terrain.Town] = new Color("7d4a3c"),
    };

    /// <summary>Grass, mud, wheat and sunflowers, as the minimap shows them outside the desert.</summary>
    private static readonly Dictionary<Terrain, Color> FarmlandColors = new(DesertColors)
    {
        [Terrain.Sand] = new Color("666441"),
        [Terrain.Rock] = new Color("77736a"),
        [Terrain.Dunes] = new Color("4f3e2d"),
        [Terrain.Mountain] = new Color("2b3022"),
        [Terrain.Crystal] = new Color("cda145"),
        [Terrain.RichCrystal] = new Color("f0a01a"),
        [Terrain.Water] = new Color("2b4c5c"),
        [Terrain.Forest] = new Color("1f2e17"),
        [Terrain.Town] = new Color("5c4b44"),
    };

    private MapData? _map;
    private Texture2D? _picture;
    private IReadOnlyList<Texture2D?> _markers = [];

    /// <summary>Raised with the index of the start position that was clicked.</summary>
    public event Action<int>? StartClicked;

    private float MarkerRadius => Math.Clamp(Size.X * 0.045f, 14, 24);

    public override void _Ready()
    {
        MouseDefaultCursorShape = CursorShape.PointingHand;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    /// <param name="markers">The badge of the player on each start position, or null where it is free.</param>
    public void ShowMap(MapData map, IReadOnlyList<Texture2D?> markers)
    {
        if (_map != map)
        {
            _map = map;
            _picture = Paint(map);
        }
        _markers = markers;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_map is null)
        {
            return;
        }
        Rect2 area = Area(_map);
        DrawTextureRect(_picture, area, false);
        DrawRect(area, MenuTheme.Accent, false, 2);
        for (int i = 0; i < _markers.Count; i++)
        {
            Vector2 center = MarkerCenter(i);
            DrawCircle(center, MarkerRadius + 3, Colors.Black, antialiased: true);
            if (_markers[i] is { } badge)
            {
                Vector2 size = Vector2.One * (MarkerRadius + 3) * 2.1f;
                DrawTextureRect(badge, new Rect2(center - size / 2, size), false);
                continue;
            }
            DrawCircle(center, MarkerRadius, new Color("38241f"), antialiased: true);
            Font font = ThemeDB.FallbackFont;
            string number = $"{i + 1}";
            int fontSize = (int)(MarkerRadius * 1.2f);
            Vector2 extent = font.GetStringSize(number, fontSize: fontSize);
            var baseline = center + new Vector2(-extent.X / 2, (font.GetAscent(fontSize) - font.GetDescent(fontSize)) / 2);
            DrawString(font, baseline, number, fontSize: fontSize, modulate: MenuTheme.Text);
        }
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
        {
            return;
        }
        for (int i = 0; i < _markers.Count; i++)
        {
            if (click.Position.DistanceTo(MarkerCenter(i)) <= MarkerRadius + 6)
            {
                AcceptEvent();
                StartClicked?.Invoke(i);
                return;
            }
        }
    }

    private Vector2 MarkerCenter(int index)
    {
        Rect2 area = Area(_map!);
        TilePoint tile = _map!.StartPositions[index];
        return area.Position + new Vector2((tile.X + 0.5f) / _map.Width, (tile.Y + 0.5f) / _map.Height) * area.Size;
    }

    /// <summary>The largest area with the shape of the map that fits, centered.</summary>
    private Rect2 Area(MapData map)
    {
        float scale = Math.Min(Size.X / map.Width, Size.Y / map.Height);
        var size = new Vector2(map.Width, map.Height) * scale;
        return new Rect2((Size - size) / 2, size);
    }

    private static ImageTexture Paint(MapData map)
    {
        Dictionary<Terrain, Color> colors = App.App.Instance.Edition.InDesert ? DesertColors : FarmlandColors;
        Image image = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.Rgb8);
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                image.SetPixel(x, y, colors[map.TerrainAt(x, y)]);
            }
        }
        return ImageTexture.CreateFromImage(image);
    }
}
