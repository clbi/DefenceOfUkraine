using System.Runtime.InteropServices;
using Godot;

namespace Sandbreaker.Game.Match;

/// <summary>
/// Collects sprites from the atlas and draws them all with one call. Hundreds of units with
/// shadows, turrets and team colors would otherwise need thousands of calls every frame.
/// </summary>
public sealed class SpriteBatch(ArtLibrary art)
{
    private readonly List<Vector2> _points = [];
    private readonly List<Vector2> _uvs = [];
    private readonly List<Color> _colors = [];
    private readonly List<int> _indices = [];
    private readonly Vector2 _texel = Vector2.One / art.Atlas.GetSize();

    /// <summary>Only sprites that touch this area are drawn.</summary>
    public Rect2 Area { get; set; }

    public void Clear()
    {
        _points.Clear();
        _uvs.Clear();
        _colors.Clear();
        _indices.Clear();
    }

    /// <summary>Lets a node draw batches. The atlas has its colors multiplied by alpha, so it needs this material.</summary>
    public static void Prepare(CanvasItem node, CanvasItem.TextureFilterEnum filter)
    {
        node.TextureFilter = filter;
        node.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.PremultAlpha };
    }

    /// <summary>Adds one frame that stands on a place on the map.</summary>
    /// <param name="angle">Radians. 0 faces east. Picks the drawn direction, or turns the picture if there are none.</param>
    /// <param name="light">Adds light to what is behind instead of covering it.</param>
    public void Add(Sprite sprite, int frame, Vector2 place, float angle, Color color, float scale = 1, bool light = false)
    {
        int index = sprite.Directions > 0 ? frame * sprite.Directions + sprite.DirectionOf(angle) : frame;
        if (index >= sprite.Cells.Length)
        {
            return;
        }
        AtlasCell cell = sprite.Cells[index];
        scale *= sprite.Scale;
        float rotation = sprite.Directions > 0 ? 0 : angle;
        Vector2 center = place + (cell.Offset - sprite.AnchorOffset).Rotated(rotation) * scale;
        Vector2 half = cell.Size * (0.5f * scale);
        float reach = half.X + half.Y;
        if (reach == 0 || center.X + reach < Area.Position.X || center.Y + reach < Area.Position.Y
            || center.X - reach > Area.End.X || center.Y - reach > Area.End.Y)
        {
            return;
        }
        Vector2 right, down;
        if (rotation == 0)
        {
            right = new Vector2(half.X, 0);
            down = new Vector2(0, half.Y);
        }
        else
        {
            (float sin, float cos) = MathF.SinCos(rotation);
            right = new Vector2(cos * half.X, sin * half.X);
            down = new Vector2(-sin * half.Y, cos * half.Y);
        }
        AddQuad(center - right - down, center + right - down, center + right + down, center - right + down,
            cell.Origin, cell.Size, color, light);
    }

    /// <summary>Adds a sprite with its team and glow layers.</summary>
    public void AddWithTeam(Sprite sprite, int frame, Vector2 center, float rotation, Color color, Color team)
    {
        Add(sprite, frame, center, rotation, color);
        if (sprite.Team is not null)
        {
            Add(sprite.Team, frame, center, rotation, team);
        }
        if (sprite.Glow is not null)
        {
            Add(sprite.Glow, frame, center, rotation, color, light: true);
        }
    }

    public void AddRect(Rect2 rect, Color color)
    {
        Vector2 end = rect.End;
        AddQuad(rect.Position, new Vector2(end.X, rect.Position.Y), end, new Vector2(rect.Position.X, end.Y),
            art.White, Vector2.Zero, color);
    }

    public void AddOutline(Rect2 rect, float width, Color color)
    {
        Vector2 size = rect.Size;
        AddRect(new Rect2(rect.Position, new Vector2(size.X, width)), color);
        AddRect(new Rect2(rect.Position + new Vector2(0, size.Y - width), new Vector2(size.X, width)), color);
        AddRect(new Rect2(rect.Position, new Vector2(width, size.Y)), color);
        AddRect(new Rect2(rect.Position + new Vector2(size.X - width, 0), new Vector2(width, size.Y)), color);
    }

    public void AddLine(Vector2 from, Vector2 to, float width, Color color)
    {
        Vector2 side = (to - from).Orthogonal().Normalized() * (width / 2);
        AddQuad(from + side, to + side, to - side, from - side, art.White, Vector2.Zero, color);
    }

    public void AddCircle(Vector2 center, float radius, float width, Color color)
    {
        const int sides = 48;
        Vector2 last = center + new Vector2(radius, 0);
        for (int i = 1; i <= sides; i++)
        {
            Vector2 next = center + Vector2.FromAngle(i * MathF.Tau / sides) * radius;
            AddLine(last, next, width, color);
            last = next;
        }
    }

    /// <summary>Sends everything to a node. Call from its _Draw.</summary>
    public void Flush(CanvasItem target)
    {
        if (_indices.Count == 0)
        {
            return;
        }
        RenderingServer.CanvasItemAddTriangleArray(
            target.GetCanvasItem(), CollectionsMarshal.AsSpan(_indices), CollectionsMarshal.AsSpan(_points),
            CollectionsMarshal.AsSpan(_colors), CollectionsMarshal.AsSpan(_uvs),
            ReadOnlySpan<int>.Empty, ReadOnlySpan<float>.Empty, art.Atlas.GetRid(), -1);
    }

    private void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector2 origin, Vector2 size, Color color, bool light = false)
    {
        color = new Color(color.R * color.A, color.G * color.A, color.B * color.A, light ? 0 : color.A);
        int first = _points.Count;
        _points.Add(a);
        _points.Add(b);
        _points.Add(c);
        _points.Add(d);
        Vector2 topLeft = origin * _texel, bottomRight = (origin + size) * _texel;
        _uvs.Add(topLeft);
        _uvs.Add(new Vector2(bottomRight.X, topLeft.Y));
        _uvs.Add(bottomRight);
        _uvs.Add(new Vector2(topLeft.X, bottomRight.Y));
        for (int i = 0; i < 4; i++)
        {
            _colors.Add(color);
        }
        _indices.Add(first);
        _indices.Add(first + 1);
        _indices.Add(first + 2);
        _indices.Add(first);
        _indices.Add(first + 2);
        _indices.Add(first + 3);
    }
}
