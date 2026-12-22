using Godot;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Game.Menus;

/// <summary>What stands on a start position in the preview. No symbol means that it is free.</summary>
public sealed record StartMarker(Texture2D? Symbol, Color Color);

/// <summary>A small picture of a map with its start positions. Click a position to choose it.</summary>
public partial class MapPreview : Control
{
    private static readonly Dictionary<Terrain, Color> TerrainColors = new()
    {
        [Terrain.Sand] = new Color("a8835a"),
        [Terrain.Rock] = new Color("6a5b51"),
        [Terrain.Dunes] = new Color("b89060"),
        [Terrain.Mountain] = new Color("2e2725"),
        [Terrain.Crystal] = new Color("a45fd8"),
        [Terrain.RichCrystal] = new Color("b4fff2"),
        [Terrain.Water] = new Color("35586b"),
        [Terrain.Bridge] = new Color("b9b2a4"),
        [Terrain.Forest] = new Color("24381f"),
        [Terrain.Town] = new Color("7d4a3c"),
    };

    private MapData? _map;
    private Texture2D? _picture;
    private IReadOnlyList<StartMarker> _markers = [];

    /// <summary>Raised with the index of the start position that was clicked.</summary>
    public event Action<int>? StartClicked;

    private float MarkerRadius => Math.Clamp(Size.X * 0.045f, 14, 24);

    public override void _Ready() => MouseDefaultCursorShape = CursorShape.PointingHand;

    public void ShowMap(MapData map, IReadOnlyList<StartMarker> markers)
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
            StartMarker marker = _markers[i];
            DrawCircle(center, MarkerRadius + 3, Colors.Black);
            DrawCircle(center, MarkerRadius, marker.Symbol is null ? new Color("38241f") : marker.Color);
            if (marker.Symbol is not null)
            {
                Color ink = marker.Color.Luminance > 0.5f ? Colors.Black : Colors.White;
                var size = new Vector2(MarkerRadius, MarkerRadius) * 1.3f;
                DrawTextureRect(marker.Symbol, new Rect2(center - size / 2, size), false, ink);
                continue;
            }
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
        Image image = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.Rgb8);
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                image.SetPixel(x, y, TerrainColors[map.TerrainAt(x, y)]);
            }
        }
        return ImageTexture.CreateFromImage(image);
    }
}
