using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.Scenario;

namespace Sandbreaker.Simulation.State;

/// <summary>
/// The full match state. Lists are always in id order, which is the only order the rules may use.
/// </summary>
public sealed class World
{
    public int Width;
    public int Height;
    public int Tick;
    public int NextId = 1;
    public DeterministicRandom Random = new(0);

    /// <summary>Terrain never changes after the start.</summary>
    public Terrain[] Terrain = [];

    /// <summary>Crystal left per tile, and the most it can grow back to.</summary>
    public int[] Crystal = [];
    public int[] CrystalMax = [];

    /// <summary>1 where a foundation has been laid.</summary>
    public byte[] Foundation = [];

    /// <summary>Ticks of digging per tile. A trench once it reaches <see cref="TrenchRules.DigTicks"/>.</summary>
    public byte[] Trench = [];

    public Player[] Players = [];
    public List<Unit> Units = [];
    public List<Building> Buildings = [];
    public List<Projectile> Projectiles = [];
    public List<SandBeast> Beasts = [];

    /// <summary>Spaceport price per unit type in percent.</summary>
    public int[] SpaceportPrices = [];

    /// <summary>Seat that paused the match, or -1.</summary>
    public int PausedBy = -1;
    public bool Finished;
    /// <summary>Winning team when <see cref="Finished"/>, or -1 for a draw.</summary>
    public int WinningTeam = -1;

    /// <summary>State of the campaign mission. Empty in a skirmish.</summary>
    public ScenarioState Scenario = new();

    // Lookups derived from the lists above. Never iterate the dictionaries.
    private readonly Dictionary<int, Unit> _unitsById = [];
    private readonly Dictionary<int, Building> _buildingsById = [];

    /// <summary>Building id per tile, or 0. Derived.</summary>
    public int[] BuildingAt = [];

    public int CellCount => Width * Height;
    public int CellOf(int tileX, int tileY) => tileY * Width + tileX;
    public int CellX(int cell) => cell % Width;
    public int CellY(int cell) => cell / Width;
    public bool InBounds(int tileX, int tileY) => (uint)tileX < (uint)Width && (uint)tileY < (uint)Height;
    public int CellAtWorld(int x, int y) =>
        CellOf(Math.Clamp(x / WorldMath.TileSize, 0, Width - 1), Math.Clamp(y / WorldMath.TileSize, 0, Height - 1));

    public Unit? FindUnit(int id) => _unitsById.GetValueOrDefault(id);
    public Building? FindBuilding(int id) => _buildingsById.GetValueOrDefault(id);

    public bool AreAllies(int seatA, int seatB) =>
        seatA == seatB || Players[seatA].Team == Players[seatB].Team;

    internal void Add(Unit unit)
    {
        Units.Add(unit);
        _unitsById[unit.Id] = unit;
    }

    internal void Add(Building building)
    {
        Buildings.Add(building);
        _buildingsById[building.Id] = building;
        MarkBuilding(building, building.Id);
    }

    internal void RemoveDead()
    {
        foreach (Unit unit in Units)
        {
            if (unit.IsDead)
            {
                _unitsById.Remove(unit.Id);
            }
        }
        foreach (Building building in Buildings)
        {
            if (building.IsDead)
            {
                _buildingsById.Remove(building.Id);
                MarkBuilding(building, 0);
            }
        }
        Units.RemoveAll(unit => unit.IsDead);
        Buildings.RemoveAll(building => building.IsDead);
    }

    private void MarkBuilding(Building building, int value)
    {
        for (int y = building.TileY; y < building.TileY + building.Def.Height; y++)
        {
            for (int x = building.TileX; x < building.TileX + building.Def.Width; x++)
            {
                BuildingAt[CellOf(x, y)] = value;
            }
        }
    }

    /// <summary>Reads, writes, hashes or dumps everything. Call on a world made from the same map and data.</summary>
    internal void Sync(StateSync s, GameData data)
    {
        s.Section("World");
        s.Int(ref Tick);
        s.Int(ref NextId);
        Random.Sync(s);
        s.IntArray(Crystal);
        s.IntArray(CrystalMax);
        s.Bytes(ref Foundation);
        s.Bytes(ref Trench);
        s.IntArray(SpaceportPrices);
        s.Int(ref PausedBy);
        s.Bool(ref Finished);
        s.Int(ref WinningTeam);
        foreach (Player player in Players)
        {
            s.Section($"Player {player.Seat}");
            player.Sync(s);
        }
        s.ObjectList(Units, () => new Unit(), (item, sync) => item.Sync(sync));
        s.ObjectList(Buildings, () => new Building(), (item, sync) => item.Sync(sync));
        s.ObjectList(Projectiles, () => new Projectile(), (item, sync) => item.Sync(sync));
        s.ObjectList(Beasts, () => new SandBeast(), (item, sync) => item.Sync(sync));
        Scenario.Sync(s);
        if (s.IsReading)
        {
            Rebuild(data);
        }
    }

    private void Rebuild(GameData data)
    {
        if (Foundation.Length != CellCount || Trench.Length != CellCount || Players.Any(player => player.Vision.Length != CellCount))
        {
            throw new InvalidDataException("The saved state does not fit the map.");
        }
        foreach (Player player in Players)
        {
            player.Bind(data);
        }
        _unitsById.Clear();
        _buildingsById.Clear();
        Array.Clear(BuildingAt);
        foreach (Unit unit in Units)
        {
            unit.Bind(data);
            if ((uint)unit.Cell >= (uint)CellCount || (uint)unit.Owner >= (uint)Players.Length)
            {
                throw new InvalidDataException("A saved unit is outside the map.");
            }
            _unitsById[unit.Id] = unit;
        }
        foreach (Building building in Buildings)
        {
            building.Bind(data);
            if (building.TileX < 0 || building.TileY < 0 || building.TileX + building.Def.Width > Width
                || building.TileY + building.Def.Height > Height || (uint)building.Owner >= (uint)Players.Length)
            {
                throw new InvalidDataException("A saved building is outside the map.");
            }
            _buildingsById[building.Id] = building;
            MarkBuilding(building, building.Id);
        }
    }
}
