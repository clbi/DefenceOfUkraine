using System.Runtime.InteropServices;
using Godot;

namespace Sandbreaker.Game.Match;

/// <summary>
/// Collects sprites from the atlas and draws them all with one call. Hundreds of units with
/// shadows, turrets and team colors would otherwise need thousands of calls every frame.
/// </summary>
public sealed class SpriteBatch(ArtLibrary art)
{
    /// <summary>Height of the band where a sunk sprite fades into the dark, in world pixels.</summary>
    private const float SunkFade = 4;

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
    /// <param name="sunk">How far the sprite stands below the ground, in world pixels. Only what is above the place is drawn. For sprites with drawn directions.</param>
    public void Add(Sprite sprite, int frame, Vector2 place, float angle, Color color, float scale = 1, bool light = false, float sunk = 0)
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
        if (sunk > 0)
        {
            AddSunk(new Rect2(center - half + new Vector2(0, sunk), half * 2), place.Y, cell, color, light);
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
    public void AddWithTeam(Sprite sprite, int frame, Vector2 center, float rotation, Color color, Color team, float sunk = 0)
    {
        Add(sprite, frame, center, rotation, color, sunk: sunk);
        if (sprite.Team is not null)
        {
            Add(sprite.Team, frame, center, rotation, team, sunk: sunk);
        }
        if (sprite.Glow is not null)
        {
            Add(sprite.Glow, frame, center, rotation, color, light: true, sunk: sunk);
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

    /// <summary>The part of a picture above a line, fading out just before it.</summary>
    private void AddSunk(Rect2 rect, float ground, AtlasCell cell, Color color, bool light)
    {
        float solid = Math.Clamp(ground - SunkFade, rect.Position.Y, rect.End.Y), end = Math.Clamp(ground, rect.Position.Y, rect.End.Y);
        AddBand(rect.Position.Y, solid, color);
        AddBand(solid, end, color with { A = 0 });

        void AddBand(float top, float bottom, Color last)
        {
            if (bottom <= top)
            {
                return;
            }
            float from = (top - rect.Position.Y) / rect.Size.Y, to = (bottom - rect.Position.Y) / rect.Size.Y;
            AddQuad(new Vector2(rect.Position.X, top), new Vector2(rect.End.X, top), new Vector2(rect.End.X, bottom), new Vector2(rect.Position.X, bottom),
                cell.Origin + new Vector2(0, cell.Size.Y * from), new Vector2(cell.Size.X, cell.Size.Y * (to - from)), color, light, last);
        }
    }

    /// <param name="last">Color at the lower corners c and d, if it differs.</param>
    private void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector2 origin, Vector2 size, Color color, bool light = false, Color? last = null)
    {
        Color upper = Multiplied(color), lower = last is { } other ? Multiplied(other) : upper;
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
            _colors.Add(i < 2 ? upper : lower);
        }
        _indices.Add(first);
        _indices.Add(first + 1);
        _indices.Add(first + 2);
        _indices.Add(first);
        _indices.Add(first + 2);
        _indices.Add(first + 3);

        Color Multiplied(Color c) => new(c.R * c.A, c.G * c.A, c.B * c.A, light ? 0 : c.A);
    }
}
