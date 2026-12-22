using Godot;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>
/// The ground, crystals, foundations, bridges, trees and ruins. A shader paints the ground from the
/// kind of each tile. The rest are ordinary tiles with pictures at double density.
/// </summary>
public partial class TerrainView : Node2D
{
    public const int TilePixels = 32;

    /// <summary>Picture pixels per tile.</summary>
    private const int Density = 64;
    private const int CrystalVariants = 6;
    private static readonly Vector2I CrystalCell = new(96, 128);
    private static readonly string[] GroundPictures = ["sand", "dunes", "rock", "mountain", "cliff", "wobble"];

    /// <summary>Ground pictures for water and towns, which only the shader of Defence of Ukraine asks for.</summary>
    private static readonly string[] SceneryPictures = ["town", "water"];
    /// <summary>North, east, south and west, as in the sheets with one cell per set of neighbors.</summary>
    private static readonly Vector2I[] Sides = [Vector2I.Up, Vector2I.Right, Vector2I.Down, Vector2I.Left];
    private const int BridgeWidth = 5;
    private const int BridgeRepeat = 4;

    /// <summary>Tree pictures: broadleaf trees come first in the sheet, then the pines.</summary>
    private const int BroadleafTrees = 7;
    private const int Pines = 5;

    private readonly Simulation.Simulation _simulation;
    private readonly World _world;
    private readonly Sight _sight;
    private readonly byte[] _crystalLevel;
    private readonly byte[] _foundation;
    private readonly TileMapLayer _crystals;
    private readonly TileMapLayer _slabs;

    /// <summary>What is known of the digging on each tile.</summary>
    private readonly Digging[] _digging;
    private readonly TileMapLayer? _trenches;
    private readonly TileMapLayer? _unfinished;

    private enum Digging : byte { None, Started, Finished }

    public TerrainView(Simulation.Simulation simulation, Sight sight)
    {
        World world = simulation.World;
        _simulation = simulation;
        _world = world;
        _sight = sight;
        _crystalLevel = new byte[world.CellCount];
        _foundation = new byte[world.CellCount];
        _digging = new Digging[world.CellCount];

        AddGround();
        AddRoads();
        AddBridges();
        _slabs = AddLayer(new Vector2I(Density, Density), Vector2I.Zero, "foundation_slab");
        if (simulation.Data.Rules.Trenches is not null)
        {
            _unfinished = AddLayer(new Vector2I(Density, Density), Vector2I.Zero, "trench");
            _unfinished.Modulate = new Color(1, 1, 1, 0.5f);
            _trenches = AddLayer(new Vector2I(Density, Density), Vector2I.Zero, "trench");
        }
        // Tall crystals reach above their tile and must cover those behind them.
        _crystals = AddLayer(CrystalCell, new Vector2I(0, 16), "crystal", "rich_crystal");
        _crystals.YSortEnabled = true;
        for (int cell = 0; cell < world.CellCount; cell++)
        {
            _crystalLevel[cell] = CrystalLevel(cell);
            DrawCrystal(cell);
        }
        AddTreesAndRuins();
        Refresh();
    }

    /// <summary>Shows what changed on the tiles in sight.</summary>
    public void Refresh()
    {
        for (int cell = 0; cell < _world.CellCount; cell++)
        {
            bool crystalChanged = _world.CrystalMax[cell] > 0 && _crystalLevel[cell] != CrystalLevel(cell);
            bool slabChanged = _foundation[cell] != _world.Foundation[cell];
            bool trenchChanged = _digging[cell] != DiggingAt(cell);
            if ((!crystalChanged && !slabChanged && !trenchChanged) || !_sight.SeesCell(cell))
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
            if (trenchChanged)
            {
                _digging[cell] = DiggingAt(cell);
                Vector2I tile = TileOf(cell);
                DrawTrench(tile);
                foreach (Vector2I side in Sides)
                {
                    DrawTrench(tile + side);
                }
            }
        }
    }

    private Digging DiggingAt(int cell) =>
        _simulation.IsTrench(cell) ? Digging.Finished : _world.Trench[cell] > 0 ? Digging.Started : Digging.None;

    /// <summary>Draws one tile of a trench so that it opens towards its neighbors.</summary>
    private void DrawTrench(Vector2I tile)
    {
        Digging state = At(tile);
        int neighbors = 0;
        for (int i = 0; i < Sides.Length; i++)
        {
            // Finished tiles do not open towards the one being dug, or there would be a hole in the bank.
            Digging next = At(tile + Sides[i]);
            neighbors |= next == Digging.Finished || (next == Digging.Started && state == Digging.Started) ? 1 << i : 0;
        }
        var picture = new Vector2I(neighbors % 4, neighbors / 4);
        _trenches?.SetCell(tile, state == Digging.Finished ? 0 : -1, picture);
        _unfinished?.SetCell(tile, state == Digging.Started ? 0 : -1, picture);

        Digging At(Vector2I place) => _world.InBounds(place.X, place.Y) ? _digging[_world.CellOf(place.X, place.Y)] : Digging.None;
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
        byte[] scenery = new byte[_world.CellCount * 4];
        var ground = new TileMapLayer { TileSet = tiles, CollisionEnabled = false, NavigationEnabled = false };
        for (int cell = 0; cell < _world.CellCount; cell++)
        {
            Terrain kind = _world.Terrain[cell];
            kinds[cell * 4] = Full(kind is Terrain.Rock or Terrain.Mountain);
            kinds[cell * 4 + 1] = Full(kind == Terrain.Dunes);
            kinds[cell * 4 + 2] = Full(kind == Terrain.Mountain);
            kinds[cell * 4 + 3] = Full(kind is Terrain.Crystal or Terrain.RichCrystal);
            scenery[cell * 4] = Full(kind is Terrain.Water or Terrain.Bridge);
            scenery[cell * 4 + 1] = Full(kind == Terrain.Bridge);
            scenery[cell * 4 + 2] = Full(kind == Terrain.Forest);
            scenery[cell * 4 + 3] = Full(kind == Terrain.Town);
            ground.SetCell(TileOf(cell), 0, Vector2I.Zero);
        }
        Image heights = Image.CreateFromData(_world.Width, _world.Height, false, Image.Format.R8, MountainHeights());
        Image cells = Image.CreateFromData(_world.Width, _world.Height, false, Image.Format.Rgba8, kinds);

        var material = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(App.App.Instance.Edition.ArtPath("terrain/ground.gdshader")) };
        material.SetShaderParameter("cells", ImageTexture.CreateFromImage(cells));
        material.SetShaderParameter("heights", ImageTexture.CreateFromImage(heights));
        foreach (string picture in GroundPictures)
        {
            material.SetShaderParameter(picture, ArtLibrary.TerrainTexture(picture));
        }
        if (HasScenery)
        {
            Image wild = Image.CreateFromData(_world.Width, _world.Height, false, Image.Format.Rgba8, scenery);
            material.SetShaderParameter("scenery", ImageTexture.CreateFromImage(wild));
            foreach (string picture in SceneryPictures)
            {
                material.SetShaderParameter(picture, ArtLibrary.TerrainTexture(picture));
            }
        }
        ground.Material = material;
        AddChild(ground);

        static byte Full(bool there) => there ? byte.MaxValue : (byte)0;
    }

    private static bool HasScenery => ResourceLoader.Exists(App.App.Instance.Edition.ArtPath("terrain/trees.png"));

    /// <summary>A road is one long picture that bends with its line.</summary>
    private void AddRoads()
    {
        foreach (MapRoad road in _simulation.Map.Roads)
        {
            AddChild(new Line2D
            {
                Points = Rounded([.. road.Points.Select(point => new Vector2(point.X + 0.5f, point.Y + 0.5f) * TilePixels)]),
                Width = road.Width * TilePixels,
                Texture = ArtLibrary.TerrainTexture(road.Kind == RoadKind.Runway ? "runway" : "highway"),
                TextureMode = Line2D.LineTextureMode.Tile,
                TextureRepeat = TextureRepeatEnum.Enabled,
                TextureFilter = TextureFilterEnum.LinearWithMipmaps,
                JointMode = Line2D.LineJointMode.Round,
                EndCapMode = Line2D.LineCapMode.Box,
                BeginCapMode = Line2D.LineCapMode.Box,
            });
        }
    }

    /// <summary>Cuts the corners of a line four times, which makes them round.</summary>
    private static Vector2[] Rounded(Vector2[] line)
    {
        for (int round = 0; round < 4; round++)
        {
            List<Vector2> next = [line[0]];
            for (int i = 0; i + 1 < line.Length; i++)
            {
                next.Add(line[i].Lerp(line[i + 1], 0.25f));
                next.Add(line[i].Lerp(line[i + 1], 0.75f));
            }
            next.Add(line[^1]);
            line = [.. next];
        }
        return line;
    }

    private bool Is(int x, int y, Terrain kind) =>
        x >= 0 && y >= 0 && x < _world.Width && y < _world.Height && _world.Terrain[y * _world.Width + x] == kind;

    /// <summary>
    /// Road bridges are straight and five tiles wide. The picture shows four tiles of their length and
    /// is cut into tiles.
    /// </summary>
    private void AddBridges()
    {
        if (!HasScenery || !Enumerable.Range(0, _world.CellCount).Any(cell => _world.Terrain[cell] == Terrain.Bridge))
        {
            return;
        }
        TileMapLayer layer = AddLayer(new Vector2I(Density, Density), Vector2I.Zero, "bridge_ew", "bridge_ns");
        for (int cell = 0; cell < _world.CellCount; cell++)
        {
            if (_world.Terrain[cell] != Terrain.Bridge)
            {
                continue;
            }
            Vector2I tile = TileOf(cell);
            int west = Run(tile, Vector2I.Left), north = Run(tile, Vector2I.Up);
            bool alongX = west + Run(tile, Vector2I.Right) >= north + Run(tile, Vector2I.Down);
            layer.SetCell(tile, alongX ? 0 : 1, alongX
                ? new Vector2I(west % BridgeRepeat, Math.Min(north, BridgeWidth - 1))
                : new Vector2I(Math.Min(west, BridgeWidth - 1), north % BridgeRepeat));
        }

        int Run(Vector2I from, Vector2I way)
        {
            int length = 0;
            for (Vector2I at = from + way; Is(at.X, at.Y, Terrain.Bridge); at += way)
            {
                length++;
            }
            return length;
        }
    }

    /// <summary>A tree on every forest tile. Towns get blocks of flats where two by two tiles are free, and houses.</summary>
    private void AddTreesAndRuins()
    {
        if (!HasScenery)
        {
            return;
        }
        var tiles = new TileSet { TileSize = new Vector2I(Density, Density) };
        AddSource(tiles, 0, "trees", new Vector2I(160, 160), new Vector2I(0, 24), 0);
        AddSource(tiles, 1, "houses", new Vector2I(144, 144), new Vector2I(0, 16), 0);
        // The middle of a block of flats is the corner where its four tiles meet.
        AddSource(tiles, 2, "blocks", new Vector2I(240, 240), new Vector2I(-Density / 2, 16 - Density / 2), Density / 2);
        TileMapLayer layer = AddLayer(tiles);
        layer.YSortEnabled = true;

        var built = new HashSet<Vector2I>();
        for (int cell = 0; cell < _world.CellCount; cell++)
        {
            Vector2I tile = TileOf(cell);
            uint chance = Mixed(tile);
            if (_world.Terrain[cell] == Terrain.Forest)
            {
                // Woods of one sort change slowly over the map, with a few strangers in between.
                bool pines = Mixed(tile / 14) % 5 < 2 ? chance % 9 != 0 : chance % 11 == 0;
                int tree = pines ? BroadleafTrees + (int)(chance / 16 % Pines) : (int)(chance / 16 % BroadleafTrees);
                layer.SetCell(tile, 0, new Vector2I(tree, 0));
            }
            else if (_world.Terrain[cell] == Terrain.Town && !built.Contains(tile))
            {
                Vector2I[] block = [tile, tile + Vector2I.Right, tile + Vector2I.Down, tile + Vector2I.One];
                if (chance % 3 != 0 && block.All(part => Is(part.X, part.Y, Terrain.Town) && !built.Contains(part)))
                {
                    built.UnionWith(block);
                    layer.SetCell(tile, 2, new Vector2I((int)(chance / 16 % 6), 0));
                }
                else if (chance % 8 != 1)
                {
                    layer.SetCell(tile, 1, new Vector2I((int)(chance / 16 % 8), 0));
                }
            }
        }
    }

    /// <summary>A number that looks random but is always the same for a tile.</summary>
    private static uint Mixed(Vector2I tile)
    {
        uint mixed = ((uint)tile.X * 374761393u) + ((uint)tile.Y * 668265263u);
        mixed = (mixed ^ (mixed >> 13)) * 1274126177u;
        return mixed ^ (mixed >> 16);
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
            AddSource(tiles, i, pictures[i], cellSize, lift, 0);
        }
        return AddLayer(tiles);
    }

    private TileMapLayer AddLayer(TileSet tiles)
    {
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

    /// <param name="depth">Picture pixels from the middle of the tile south to the point that decides what is in front.</param>
    private static void AddSource(TileSet tiles, int id, string picture, Vector2I cellSize, Vector2I lift, int depth)
    {
        var source = new TileSetAtlasSource
        {
            Texture = ArtLibrary.TerrainTexture(picture),
            TextureRegionSize = cellSize,
        };
        Vector2I grid = source.GetAtlasGridSize();
        for (int y = 0; y < grid.Y; y++)
        {
            for (int x = 0; x < grid.X; x++)
            {
                source.CreateTile(new Vector2I(x, y));
                TileData tile = source.GetTileData(new Vector2I(x, y), 0);
                tile.TextureOrigin = lift;
                tile.YSortOrigin = depth;
            }
        }
        tiles.AddSource(source, id);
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
        int variant = (int)(Mixed(tile) % CrystalVariants);
        _crystals.SetCell(
            tile,
            level == 0 ? -1 : _world.Terrain[cell] == Terrain.RichCrystal ? 1 : 0,
            new Vector2I(variant, Math.Max(level - 1, 0)));
    }
}
