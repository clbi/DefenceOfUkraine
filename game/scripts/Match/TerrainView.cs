using Godot;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>
/// The ground, crystals and foundations. A shader paints the ground from the kind of each tile.
/// Crystals and foundations are ordinary tiles with pictures at double density.
/// </summary>
public partial class TerrainView : Node2D
{
    public const int TilePixels = 32;

    /// <summary>Picture pixels per tile.</summary>
    private const int Density = 64;
    private const int CrystalVariants = 6;
    private static readonly Vector2I CrystalCell = new(96, 128);
    private static readonly string[] GroundPictures = ["sand", "dunes", "rock", "mountain", "cliff", "wobble"];

    private readonly World _world;
    private readonly Sight _sight;
    private readonly byte[] _crystalLevel;
    private readonly byte[] _foundation;
    private readonly TileMapLayer _crystals;
    private readonly TileMapLayer _slabs;

    public TerrainView(World world, Sight sight)
    {
        _world = world;
        _sight = sight;
        _crystalLevel = new byte[world.CellCount];
        _foundation = new byte[world.CellCount];

        AddGround();
        _slabs = AddLayer(new Vector2I(Density, Density), Vector2I.Zero, "foundation_slab");
        // Tall crystals reach above their tile and must cover those behind them.
        _crystals = AddLayer(CrystalCell, new Vector2I(0, 16), "crystal", "rich_crystal");
        _crystals.YSortEnabled = true;
        for (int cell = 0; cell < world.CellCount; cell++)
        {
            _crystalLevel[cell] = CrystalLevel(cell);
            DrawCrystal(cell);
        }
        Refresh();
    }

    /// <summary>Shows what changed on the tiles in sight.</summary>
    public void Refresh()
    {
        for (int cell = 0; cell < _world.CellCount; cell++)
        {
            bool crystalChanged = _world.CrystalMax[cell] > 0 && _crystalLevel[cell] != CrystalLevel(cell);
            bool slabChanged = _foundation[cell] != _world.Foundation[cell];
            if ((!crystalChanged && !slabChanged) || !_sight.SeesCell(cell))
            {
                continue;
            }
            if (crystalChanged)
            {
                _crystalLevel[cell] = CrystalLevel(cell);
                DrawCrystal(cell);
            }
            if (slabChanged)
            {
                _foundation[cell] = _world.Foundation[cell];
                Vector2I tile = TileOf(cell);
                _slabs.SetCell(tile, _foundation[cell] == 0 ? -1 : 0, new Vector2I((tile.X * 7 + tile.Y * 13) % 4, 0));
            }
        }
    }

    private Vector2I TileOf(int cell) => new(_world.CellX(cell), _world.CellY(cell));

    private void AddGround()
    {
        // The tiles only carry the shader, which finds its place in the world by itself.
        Image blank = Image.CreateEmpty(TilePixels, TilePixels, false, Image.Format.Rgb8);
        blank.Fill(Colors.White);
        var source = new TileSetAtlasSource
        {
            Texture = ImageTexture.CreateFromImage(blank),
            TextureRegionSize = new Vector2I(TilePixels, TilePixels),
        };
        source.CreateTile(Vector2I.Zero);
        var tiles = new TileSet { TileSize = new Vector2I(TilePixels, TilePixels) };
        tiles.AddSource(source, 0);

        byte[] kinds = new byte[_world.CellCount * 4];
        var ground = new TileMapLayer { TileSet = tiles, CollisionEnabled = false, NavigationEnabled = false };
        for (int cell = 0; cell < _world.CellCount; cell++)
        {
            Terrain kind = _world.Terrain[cell];
            kinds[cell * 4] = Full(kind is Terrain.Rock or Terrain.Mountain);
            kinds[cell * 4 + 1] = Full(kind == Terrain.Dunes);
            kinds[cell * 4 + 2] = Full(kind == Terrain.Mountain);
            kinds[cell * 4 + 3] = Full(kind is Terrain.Crystal or Terrain.RichCrystal);
            ground.SetCell(TileOf(cell), 0, Vector2I.Zero);
        }
        Image heights = Image.CreateFromData(_world.Width, _world.Height, false, Image.Format.R8, MountainHeights());
        Image cells = Image.CreateFromData(_world.Width, _world.Height, false, Image.Format.Rgba8, kinds);

        var material = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>("res://assets/art/terrain/ground.gdshader") };
        material.SetShaderParameter("cells", ImageTexture.CreateFromImage(cells));
        material.SetShaderParameter("heights", ImageTexture.CreateFromImage(heights));
        foreach (string picture in GroundPictures)
        {
            material.SetShaderParameter(picture, ArtLibrary.TerrainTexture(picture));
        }
        ground.Material = material;
        AddChild(ground);

        static byte Full(bool there) => there ? byte.MaxValue : (byte)0;
    }

    /// <summary>Mountains rise from their edge toward the middle.</summary>
    private byte[] MountainHeights()
    {
        const int peak = 4;
        const int step = byte.MaxValue / peak;
        byte[] heights = new byte[_world.CellCount];
        for (int level = 0; level < peak; level++)
        {
            for (int cell = 0; cell < _world.CellCount; cell++)
            {
                int x = _world.CellX(cell), y = _world.CellY(cell);
                // A tile gets one step higher when all its neighbors have reached the level before.
                if (_world.Terrain[cell] == Terrain.Mountain && heights[cell] == level * step
                    && Reached(x - 1, y) && Reached(x + 1, y) && Reached(x, y - 1) && Reached(x, y + 1))
                {
                    heights[cell] += step;
                }
            }

            bool Reached(int x, int y) =>
                x < 0 || y < 0 || x >= _world.Width || y >= _world.Height || heights[y * _world.Width + x] >= level * step;
        }
        return heights;
    }

    /// <summary>A layer at double density with one tile set source per picture.</summary>
    /// <param name="lift">Picture pixels that the middle of a cell sits above the middle of its tile.</param>
    private TileMapLayer AddLayer(Vector2I cellSize, Vector2I lift, params string[] pictures)
    {
        var tiles = new TileSet { TileSize = new Vector2I(Density, Density) };
        for (int i = 0; i < pictures.Length; i++)
        {
            var source = new TileSetAtlasSource
            {
                Texture = ArtLibrary.TerrainTexture(pictures[i]),
                TextureRegionSize = cellSize,
            };
            Vector2I grid = source.GetAtlasGridSize();
            for (int y = 0; y < grid.Y; y++)
            {
                for (int x = 0; x < grid.X; x++)
                {
                    source.CreateTile(new Vector2I(x, y));
                    source.GetTileData(new Vector2I(x, y), 0).TextureOrigin = lift;
                }
            }
            tiles.AddSource(source, i);
        }
        var layer = new TileMapLayer
        {
            TileSet = tiles,
            CollisionEnabled = false,
            NavigationEnabled = false,
            Scale = Vector2.One * TilePixels / Density,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        };
        AddChild(layer);
        return layer;
    }

    /// <summary>0 is empty and 3 is nearly full.</summary>
    private byte CrystalLevel(int cell)
    {
        int max = _world.CrystalMax[cell];
        return max == 0 ? (byte)0 : (byte)((_world.Crystal[cell] * 3 + max - 1) / max);
    }

    private void DrawCrystal(int cell)
    {
        if (_world.CrystalMax[cell] == 0)
        {
            return;
        }
        int level = _crystalLevel[cell];
        Vector2I tile = TileOf(cell);
        uint mixed = ((uint)tile.X * 374761393u) + ((uint)tile.Y * 668265263u);
        mixed = (mixed ^ (mixed >> 13)) * 1274126177u;
        int variant = (int)((mixed ^ (mixed >> 16)) % CrystalVariants);
        _crystals.SetCell(
            tile,
            level == 0 ? -1 : _world.Terrain[cell] == Terrain.RichCrystal ? 1 : 0,
            new Vector2I(variant, Math.Max(level - 1, 0)));
    }
}
