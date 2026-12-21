using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation;

// Creating units and buildings.
public sealed partial class Simulation
{
    /// <summary>Puts a new unit on the free tile closest to <paramref name="nearCell"/>.</summary>
    internal Unit SpawnUnit(int seat, UnitDef def, int nearCell)
    {
        Player player = World.Players[seat];
        int health = Math.Max(1, WorldMath.Percent(def.Health, player.Faction.HealthPercent));
        var unit = new Unit
        {
            Id = World.NextId++,
            TypeIndex = def.Index,
            Owner = seat,
            TrueOwner = seat,
            Health = health,
            MaxHealth = health,
            Cell = nearCell,
            X = World.CellX(nearCell) * WorldMath.TileSize + WorldMath.HalfTile,
            Y = World.CellY(nearCell) * WorldMath.TileSize + WorldMath.HalfTile,
        };
        unit.Bind(Data);
        World.Add(unit);
        return unit;
    }
}
