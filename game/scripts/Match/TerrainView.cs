using Godot;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>
/// The ground, crystals and foundations. Most layers use a "dual grid": their tiles sit half a
/// tile off, and each one is chosen from the four map tiles that meet in its middle.
/// </summary>
public partial class TerrainView : Node2D
{
    public const int TilePixels = 32;
    private static readonly string[] CrystalLevels = ["low", "medium", "high"];

    private readonly World _world;
    private readonly Sight _sight;
    private readonly byte[] _crystalLevel;
    private readonly byte[] _foundation;
    private readonly TileMapLayer _crystal;
    private readonly TileMapLayer _richCrystal;
    private readonly TileMapLayer _slabs;

    public TerrainView(World world, Sight sight)
    {
        _world = world;
        _sight = sight;
        _crystalLevel = new byte[world.CellCount];
        _foundation = new byte[world.CellCount];

        TileMapLayer sand = AddLayer(this, false, "sand");
        for (int cell = 0; cell < world.CellCount; cell++)
        {
            int x = world.CellX(cell), y = world.CellY(cell);
            sand.SetCell(new Vector2I(x, y), 0, new Vector2I(x % 4, y % 4));
            _crystalLevel[cell] = CrystalLevel(cell);
        }
        AddTerrain("dunes", Terrain.Dunes);
        _crystal = AddLayer(this, true, [.. CrystalLevels.Select(level => $"crystal_{level}")]);
        _richCrystal = AddLayer(this, true, [.. CrystalLevels.Select(level => $"rich_crystal_{level}")]);
        AddTerrain("rock", Terrain.Rock, Terrain.Mountain);
        AddTerrain("mountain", Terrain.Mountain);
        _slabs = AddLayer(this, false, "foundation_slab");

        for (int y = 0; y <= world.Height; y++)
        {
            for (int x = 0; x <= world.Width; x++)
            {
                DrawCrystal(x, y);
            }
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
            int x = _world.CellX(cell), y = _world.CellY(cell);
            if (crystalChanged)
            {
                _crystalLevel[cell] = CrystalLevel(cell);
                DrawCrystal(x, y);
                DrawCrystal(x + 1, y);
                DrawCrystal(x, y + 1);
                DrawCrystal(x + 1, y + 1);
            }
            if (slabChanged)
            {
                _foundation[cell] = _world.Foundation[cell];
                _slabs.SetCell(new Vector2I(x, y), _foundation[cell] == 0 ? -1 : 0, new Vector2I((x * 7 + y * 13) % 4, 0));
            }
        }
    }

    /// <summary>A layer with one tile set source per picture.</summary>
    public static TileMapLayer AddLayer(Node2D parent, bool dualGrid, params string[] pictures)
    {
        var tiles = new TileSet { TileSize = new Vector2I(TilePixels, TilePixels) };
        for (int i = 0; i < pictures.Length; i++)
        {
            var source = new TileSetAtlasSource
            {
                Texture = ArtLibrary.TerrainTexture(pictures[i]),
                TextureRegionSize = new Vector2I(TilePixels, TilePixels),
            };
            Vector2I grid = source.GetAtlasGridSize();
            for (int y = 0; y < grid.Y; y++)
            {
                for (int x = 0; x < grid.X; x++)
                {
                    source.CreateTile(new Vector2I(x, y));
                }
            }
            tiles.AddSource(source, i);
        }
        var layer = new TileMapLayer
        {
            TileSet = tiles,
            CollisionEnabled = false,
            NavigationEnabled = false,
            Position = dualGrid ? new Vector2(-TilePixels / 2, -TilePixels / 2) : Vector2.Zero,
        };
        parent.AddChild(layer);
        return layer;
    }

    /// <summary>Draws the dual grid tile at (x, y). Map tiles outside the map copy the nearest one inside.</summary>
    public static void SetDualTile(TileMapLayer layer, World world, int x, int y, int source, Func<int, bool> covered)
    {
        int left = Math.Max(x - 1, 0), right = Math.Min(x, world.Width - 1);
        int top = Math.Max(y - 1, 0), bottom = Math.Min(y, world.Height - 1);
        int mask = (covered(world.CellOf(left, top)) ? 1 : 0)
            + (covered(world.CellOf(right, top)) ? 2 : 0)
            + (covered(world.CellOf(left, bottom)) ? 4 : 0)
            + (covered(world.CellOf(right, bottom)) ? 8 : 0);
        layer.SetCell(new Vector2I(x, y), mask == 0 ? -1 : source, new Vector2I(mask % 4 * 4 + x % 4, mask / 4 * 4 + y % 4));
    }

    private void AddTerrain(string picture, params Terrain[] terrains)
    {
        TileMapLayer layer = AddLayer(this, true, picture);
        for (int y = 0; y <= _world.Height; y++)
        {
            for (int x = 0; x <= _world.Width; x++)
            {
                SetDualTile(layer, _world, x, y, 0, cell => terrains.Contains(_world.Terrain[cell]));
            }
        }
    }

    /// <summary>0 is empty and 3 is nearly full.</summary>
    private byte CrystalLevel(int cell)
    {
        int max = _world.CrystalMax[cell];
        return max == 0 ? (byte)0 : (byte)((_world.Crystal[cell] * 3 + max - 1) / max);
    }

    private void DrawCrystal(int x, int y)
    {
        DrawCrystal(_crystal, x, y, Terrain.Crystal);
        DrawCrystal(_richCrystal, x, y, Terrain.RichCrystal);
    }

    /// <summary>The fullest of the four map tiles decides the picture, so that there are no seams between levels.</summary>
    private void DrawCrystal(TileMapLayer layer, int x, int y, Terrain kind)
    {
        int level = 0;
        SetDualTile(layer, _world, x, y, 0, Covered);
        if (level > 1)
        {
            SetDualTile(layer, _world, x, y, level - 1, Covered);
        }

        bool Covered(int cell)
        {
            if (_world.Terrain[cell] != kind)
            {
                return false;
            }
            level = Math.Max(level, _crystalLevel[cell]);
            return _crystalLevel[cell] > 0;
        }
    }
}
