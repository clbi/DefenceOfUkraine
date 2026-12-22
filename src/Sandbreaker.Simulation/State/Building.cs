using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Simulation.State;

public sealed class Building
{
    public int Id;
    public int TypeIndex;
    public int Owner;
    public int Health;
    public int MaxHealth;

    /// <summary>Top left tile.</summary>
    public int TileX;
    public int TileY;

    /// <summary>Tiles without a foundation under them when placed. Any above 0 makes the building decay.</summary>
    public int UnsupportedTiles;
    public bool Repairing;
    public bool Primary;

    /// <summary>Tile new units drive to, or -1.</summary>
    /// <summary>Where new units go, or -1. The same for all buildings of a kind that a player has.</summary>
    public int RallyCell = -1;

    public int TurretFacing;
    public int Cooldown;
    public int AttackTarget;

    /// <summary>Harvester unloading here now, or 0.</summary>
    public int DockedUnit;

    /// <summary>Tick the building was placed, for the build animation.</summary>
    public int PlacedTick;

    public BuildingDef Def { get; private set; } = null!;
    public bool IsDead => Health <= 0;
    public int CenterX => TileX * WorldMath.TileSize + Def.Width * WorldMath.HalfTile;
    public int CenterY => TileY * WorldMath.TileSize + Def.Height * WorldMath.HalfTile;

    public bool Covers(int x, int y) =>
        x >= TileX && y >= TileY && x < TileX + Def.Width && y < TileY + Def.Height;

    internal void Bind(GameData data)
    {
        if ((uint)TypeIndex >= (uint)data.Buildings.Count)
        {
            throw new InvalidDataException("Unknown building type.");
        }
        Def = data.Buildings[TypeIndex];
    }

    public void Sync(StateSync s)
    {
        s.Int(ref Id);
        s.Int(ref TypeIndex);
        s.Int(ref Owner);
        s.Int(ref Health);
        s.Int(ref MaxHealth);
        s.Int(ref TileX);
        s.Int(ref TileY);
        s.Int(ref UnsupportedTiles);
        s.Bool(ref Repairing);
        s.Bool(ref Primary);
        s.Int(ref RallyCell);
        s.Int(ref TurretFacing);
        s.Int(ref Cooldown);
        s.Int(ref AttackTarget);
        s.Int(ref DockedUnit);
        s.Int(ref PlacedTick);
    }
}
