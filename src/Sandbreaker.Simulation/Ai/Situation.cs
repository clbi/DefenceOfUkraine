using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>
/// The match as one computer opponent knows it at one decision. The rest of the AI reads enemies,
/// crystal and terrain only from here, so this is the one place that has to respect the fog.
/// </summary>
internal sealed class Situation
{
    private const int DangerTiles = 9;
    private const int BeastDangerTiles = 10;

    private readonly PlayerView _view;

    public AiMemory Memory { get; }
    public AiProfile Profile { get; }
    public World World => _view.World;
    public GameData Data => _view.Data;
    public Simulation Rules => _view.Simulation;
    public Player Player => _view.Player;
    public int Seat => _view.Seat;
    public int Tick => World.Tick;

    /// <summary>Units under full control: not carried and not borrowed from someone else.</summary>
    public List<Unit> Units { get; }
    public List<Unit> Harvesters { get; }
    /// <summary>Armed units, except scouts and those that blow themselves up.</summary>
    public List<Unit> Army { get; }
    public List<Building> Buildings { get; }
    public List<Unit> EnemyUnits { get; }
    public List<Building> EnemyBuildings { get; }
    /// <summary>Enemies that are close to something this player or, for lack of that, an ally owns.</summary>
    public List<Unit> Threats { get; }
    public TilePoint Base { get; }

    public Situation(PlayerView view, AiMemory memory, AiProfile profile)
    {
        _view = view;
        Memory = memory;
        Profile = profile;
        Units = [.. view.OwnUnits().Where(unit => unit.TrueOwner == Seat && !unit.IsCarried && !unit.IsDead)];
        Harvesters = [.. Units.Where(unit => unit.Def.IsHarvester)];
        Army = [.. Units.Where(unit =>
            unit.Def.WeaponDef is { SelfDestruct: false } && unit.Def.Kind != Ids.Scout)];
        Buildings = [.. view.OwnBuildings().Where(building => !building.IsDead)];
        EnemyUnits = [.. view.VisibleEnemyUnits().Where(unit => !unit.IsDead)];
        EnemyBuildings = [.. view.VisibleEnemyBuildings().Where(building => !building.IsDead)];
        Base = FindBase();
        Threats = FindThreats();
    }

    public static int Distance(TilePoint a, TilePoint b) => WorldMath.Distance(a.X, a.Y, b.X, b.Y);

    public TilePoint TileOf(int cell) => new(World.CellX(cell), World.CellY(cell));
    public int CellOf(TilePoint tile) => World.CellOf(tile.X, tile.Y);
    public TilePoint TileOf(Unit unit) => TileOf(World.CellAtWorld(unit.X, unit.Y));
    public static TilePoint TileOf(Building building) => CenterOf(building.TileX, building.TileY, building.Def);
    public TilePoint TileOf(BuildingSighting seen) => CenterOf(seen.TileX, seen.TileY, Data.Buildings[seen.TypeIndex]);
    private static TilePoint CenterOf(int x, int y, BuildingDef def) => new(x + def.Width / 2, y + def.Height / 2);

    public TilePoint Clamp(int x, int y) => new(Math.Clamp(x, 0, World.Width - 1), Math.Clamp(y, 0, World.Height - 1));

    /// <summary>
    /// Settles which of two equally good tiles to take. Fixed for a tile during a match, and without a
    /// favourite side, unlike taking the first one found.
    /// </summary>
    public uint Lot(TilePoint tile) =>
        (uint)(new DeterministicRandom(Rules.Settings.Seed ^ ((ulong)CellOf(tile) << 32) ^ ((ulong)Seat << 60)).NextULong() >> 32);

    public bool IsExplored(TilePoint tile) => _view.IsExplored(CellOf(tile));
    public bool IsVisible(TilePoint tile) => _view.IsVisible(CellOf(tile));

    /// <summary>Rock without a known building. Unexplored tiles do not count, as nobody knows what is there.</summary>
    public bool IsOpenRock(int x, int y)
    {
        if (!World.InBounds(x, y))
        {
            return false;
        }
        int cell = World.CellOf(x, y);
        return _view.IsExplored(cell) && World.Terrain[cell] == Terrain.Rock && !HasKnownBuilding(cell);
    }

    /// <summary>A building the player can see now or remembers.</summary>
    private bool HasKnownBuilding(int cell) =>
        World.FindBuilding(World.BuildingAt[cell]) is { } building
        && (_view.IsVisible(cell) || World.AreAllies(Seat, building.Owner) || Memory.Buildings.Any(seen => seen.Id == building.Id));

    /// <summary>
    /// Crystal in sight, or where the map has it. The map preview in the lobby shows the fields to
    /// everyone, but not what has been harvested since. A mission has no preview, so there they have to be found.
    /// </summary>
    public bool IsKnownCrystal(int cell) =>
        _view.IsVisible(cell) ? World.Crystal[cell] > 0
        : World.CrystalMax[cell] > 0 && (_view.IsExplored(cell) || Rules.Settings.MissionId.Length == 0);

    /// <summary>The building with a role that this faction can have.</summary>
    public BuildingDef TypeOf(BuildingRole role) =>
        Data.Buildings.First(def => def.Role == role && def.IsFor(Player.Faction));

    public int CountOf(BuildingDef def) => Buildings.Count(building => building.TypeIndex == def.Index);

    /// <summary>True when every required building stands and the match allows the item.</summary>
    public bool CanBuild(BuildingDef def) =>
        def.RequiresDefs.All(required => CountOf(required) > 0) && Rules.IsUnlocked(Seat, def);

    public bool CanBuild(UnitDef def) =>
        def.ProducerDef is not null && CountOf(def.ProducerDef) > 0
        && def.RequiresDefs.All(required => CountOf(required) > 0)
        && def.IsFor(Player.Faction) && Rules.IsUnlocked(Seat, def);

    public int ValueOf(UnitDef def) => def.Cost > 0 ? def.Cost : def.Health * 2;
    public int ValueOf(IEnumerable<Unit> units) => units.Sum(unit => ValueOf(unit.Def));

    public IEnumerable<Player> Enemies() =>
        World.Players.Where(player => player.IsAlive && !World.AreAllies(Seat, player.Seat));

    public IEnumerable<Player> Allies() =>
        World.Players.Where(player => player.IsAlive && player.Seat != Seat && World.AreAllies(Seat, player.Seat));

    /// <summary>Start positions are chosen openly in the lobby. In a mission there are none.</summary>
    public TilePoint? StartOf(int seat)
    {
        MatchSettings settings = Rules.Settings;
        int position = settings.Seats[seat].StartPosition;
        return settings.MissionId.Length > 0 || (uint)position >= (uint)Rules.Map.StartPositions.Count
            ? null
            : Rules.Map.StartPositions[position];
    }

    /// <summary>Armed enemies in sight near a tile.</summary>
    public bool IsDangerous(TilePoint tile) =>
        EnemyUnits.Any(enemy => enemy.Def.WeaponDef is not null && Distance(tile, TileOf(enemy)) <= DangerTiles)
        || Memory.Buildings.Any(seen => Data.Buildings[seen.TypeIndex].WeaponDef is not null && Distance(tile, TileOf(seen)) <= DangerTiles);

    public bool IsBeastNear(TilePoint tile) => World.Beasts.Any(beast =>
        _view.CanSee(beast) && Distance(tile, TileOf(World.CellAtWorld(beast.X, beast.Y))) <= BeastDangerTiles);

    /// <summary>Where the Maw is coming up right next to a tile, or null.</summary>
    public TilePoint? SurfacingBeastAt(TilePoint tile)
    {
        foreach (SandBeast beast in World.Beasts)
        {
            TilePoint place = TileOf(World.CellAtWorld(beast.X, beast.Y));
            if (beast.Phase == SandBeastPhase.Surfacing && _view.CanSee(beast) && Distance(tile, place) <= 3)
            {
                return place;
            }
        }
        return null;
    }

    /// <summary>A random tile to look at, preferably one never seen, that vehicles can stand on.</summary>
    public TilePoint RandomSearchTile()
    {
        UnitDef vehicle = Data.Units.First(def => def.Kind == Ids.Scout);
        TilePoint best = Base;
        int bestScore = -1;
        for (int i = 0; i < 24; i++)
        {
            var tile = new TilePoint(Memory.Random.Next(World.Width), Memory.Random.Next(World.Height));
            int score = !IsExplored(tile) ? 2 : !IsVisible(tile) ? 1 : 0;
            if (score > bestScore && Rules.CanEnter(vehicle, tile.X, tile.Y))
            {
                best = tile;
                bestScore = score;
            }
        }
        return best;
    }

    public void UpdateMemory()
    {
        Memory.Buildings.RemoveAll(seen =>
            World.AreAllies(Seat, seen.Owner) || !World.Players[seen.Owner].IsAlive || IsGone(seen));
        foreach (Building building in EnemyBuildings)
        {
            BuildingSighting? seen = Memory.Buildings.Find(item => item.Id == building.Id);
            if (seen is null)
            {
                Memory.Buildings.Add(seen = new BuildingSighting { Id = building.Id });
            }
            seen.TypeIndex = building.TypeIndex;
            seen.Owner = building.Owner;
            seen.TileX = building.TileX;
            seen.TileY = building.TileY;
        }

        // Every decision keeps 31/32 of the old impression.
        for (int i = 0; i < Memory.ArmorSeen.Length; i++)
        {
            Memory.ArmorSeen[i] -= Memory.ArmorSeen[i] / 32;
        }
        for (int i = 0; i < Memory.Grudge.Length; i++)
        {
            Memory.Grudge[i] -= Memory.Grudge[i] / 256;
        }
        foreach (Unit enemy in EnemyUnits)
        {
            Memory.ArmorSeen[(int)enemy.Def.Armor] += ValueOf(enemy.Def);
        }
        foreach (Unit threat in Threats)
        {
            Memory.Grudge[threat.TrueOwner] += ValueOf(threat.Def) / 16;
        }
        if (Memory.LastHarvesterCell >= 0 && IsVisible(TileOf(Memory.LastHarvesterCell)))
        {
            Memory.LastHarvesterCell = -1;
        }
        if (EnemyUnits.Find(enemy => enemy.Def.IsHarvester) is { } harvester)
        {
            Memory.LastHarvesterCell = CellOf(TileOf(harvester));
        }
    }

    /// <summary>The place is in sight and the building is not there.</summary>
    private bool IsGone(BuildingSighting seen)
    {
        if (EnemyBuildings.Any(building => building.Id == seen.Id))
        {
            return false;
        }
        BuildingDef def = Data.Buildings[seen.TypeIndex];
        for (int y = seen.TileY; y < seen.TileY + def.Height; y++)
        {
            for (int x = seen.TileX; x < seen.TileX + def.Width; x++)
            {
                if (IsVisible(new TilePoint(x, y)))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private TilePoint FindBase()
    {
        if (Buildings.Find(building => building.Def.Role == BuildingRole.FabricationHub) is { } hub)
        {
            return TileOf(hub);
        }
        if (Buildings.Count > 0)
        {
            return new TilePoint(
                Buildings.Sum(building => TileOf(building).X) / Buildings.Count, Buildings.Sum(building => TileOf(building).Y) / Buildings.Count);
        }
        if (Units.Find(unit => unit.Def.DeployDef is not null) is { } crawler)
        {
            return TileOf(crawler);
        }
        return Units.Count > 0 ? TileOf(Units[0]) : new TilePoint(World.Width / 2, World.Height / 2);
    }

    private List<Unit> FindThreats()
    {
        List<Unit> near = [.. EnemyUnits.Where(IsNearOwn)];
        if (near.Count > 0)
        {
            return near;
        }
        List<Building> allied = [.. World.Buildings.Where(building =>
            building.Owner != Seat && World.AreAllies(Seat, building.Owner) && !building.IsDead)];
        return [.. EnemyUnits.Where(enemy => IsThreat(enemy) && IsNear(enemy, allied))];
    }

    private static bool IsThreat(Unit enemy) => enemy.Def.WeaponDef is not null || enemy.Def.CanCapture;

    private bool IsNearOwn(Unit enemy) =>
        IsThreat(enemy)
        && (IsNear(enemy, Buildings) || Harvesters.Any(harvester => Distance(TileOf(enemy), TileOf(harvester)) <= DangerTiles));

    private bool IsNear(Unit enemy, List<Building> buildings)
    {
        TilePoint tile = TileOf(enemy);
        return buildings.Any(building => Distance(tile, TileOf(building)) <= DangerTiles);
    }
}

/// <summary>The few items the AI has to know by name. Everything else it judges by its data.</summary>
/// <summary>Values of <see cref="Item.Kind"/> with a special use.</summary>
internal static class Ids
{
    public const string Scout = "scout";
    public const string Engineer = "engineer";
}
