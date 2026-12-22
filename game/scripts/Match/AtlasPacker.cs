using Godot;

namespace Sandbreaker.Game.Match;

/// <summary>One picture of a sheet: where it is in the atlas, without its empty edges.</summary>
public sealed class AtlasCell
{
    /// <summary>Top left corner in the atlas, known once the atlas is built.</summary>
    public Vector2 Origin { get; set; }

    /// <summary>Size in picture pixels, or zero when there is nothing to see.</summary>
    public required Vector2 Size { get; init; }

    /// <summary>From the middle of the full cell to the middle of what is left of it.</summary>
    public required Vector2 Offset { get; init; }
}

/// <summary>
/// Cuts sheets into cells and packs them into one texture. A unit with 32 drawn directions has
/// a lot of empty space around it, so only the part with something in it takes up room.
/// </summary>
public sealed class AtlasPacker
{
    /// <summary>The largest texture that every graphics card for Direct3D 11 or Vulkan can be trusted with.</summary>
    private const int MaxSize = 8192;

    /// <summary>Keeps neighbors apart, in the smaller versions of the texture too.</summary>
    private const int Gap = 8;

    private readonly List<(AtlasCell Cell, Image Sheet, Rect2I Source)> _waiting = [];

    private readonly List<Image> _sheets = [];

    /// <summary>Cuts a sheet into cells, row by row from the top. The packer frees the sheet when it has built the atlas.</summary>
    public AtlasCell[] Add(Image sheet, Vector2I size)
    {
        _sheets.Add(sheet);
        int columns = sheet.GetWidth() / size.X, rows = sheet.GetHeight() / size.Y;
        var cells = new AtlasCell[columns * rows];
        for (int i = 0; i < cells.Length; i++)
        {
            var full = new Rect2I(new Vector2I(i % columns, i / columns) * size, size);
            using Image region = sheet.GetRegion(full);
            Rect2I used = region.GetUsedRect();
            if (used.HasArea())
            {
                // One empty pixel around the picture gives it a smooth edge.
                used = used.Grow(1).Intersection(new Rect2I(Vector2I.Zero, size));
            }
            cells[i] = new AtlasCell { Size = used.Size, Offset = used.Position + (Vector2)used.Size / 2 - (Vector2)size / 2 };
            if (used.HasArea())
            {
                _waiting.Add((cells[i], sheet, new Rect2I(full.Position + used.Position, used.Size)));
            }
        }
        return cells;
    }

    /// <summary>Places all cells and returns the texture, with the color multiplied by the alpha.</summary>
    public ImageTexture Build(bool mipmaps)
    {
        // Shelves of cells that are about as tall waste the least space.
        _waiting.Sort(static (a, b) => b.Source.Size.Y.CompareTo(a.Source.Size.Y));
        Vector2I pen = Vector2I.Zero;
        int shelf = 0;
        foreach ((AtlasCell cell, _, Rect2I source) in _waiting)
        {
            if (pen.X + source.Size.X > MaxSize)
            {
                pen = new Vector2I(0, pen.Y + shelf + Gap);
                shelf = 0;
            }
            cell.Origin = pen;
            pen.X += source.Size.X + Gap;
            shelf = Math.Max(shelf, source.Size.Y);
        }
        int height = pen.Y + shelf;
        if (height > MaxSize)
        {
            throw new InvalidDataException($"The art needs an atlas {height} pixels high, but {MaxSize} is the most.");
        }

        using Image atlas = Image.CreateEmpty(MaxSize, height, false, Image.Format.Rgba8);
        foreach ((AtlasCell cell, Image sheet, Rect2I source) in _waiting)
        {
            atlas.BlitRect(sheet, source, (Vector2I)cell.Origin);
        }
        _waiting.Clear();
        // Waiting for the garbage collector would keep hundreds of megabytes of pictures through the match.
        _sheets.ForEach(sheet => sheet.Dispose());
        _sheets.Clear();
        atlas.PremultiplyAlpha();
        if (mipmaps)
        {
            atlas.GenerateMipmaps();
        }
        return ImageTexture.CreateFromImage(atlas);
    }
}
