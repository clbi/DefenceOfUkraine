using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation;

// Creating and removing units and buildings.
public sealed partial class Simulation
{
    /// <summary>
    /// Puts a new unit on the free tile closest to <paramref name="nearCell"/>.
    /// Returns null when there is no room within <paramref name="maxRadius"/> tiles.
    /// </summary>
    internal Unit? SpawnUnit(int seat, UnitDef def, int nearCell, int maxRadius = 12)
    {
        int cell = def.IsAircraft ? def.WeaponDef is null ? nearCell : Movement.FindFreeAir(nearCell) : Movement.FindFreeCell(def, nearCell, maxRadius);
        if (cell < 0)
        {
            return null;
        }
        Unit unit = NewUnit(seat, def, cell);
        Movement.PlaceAt(unit, cell);
        unit.PreviousX = unit.X;
        unit.PreviousY = unit.Y;
        return unit;
    }

    /// <summary>Adds a unit aboard an aircraft. It takes no room before it gets out.</summary>
    internal Unit SpawnAboard(UnitDef def, Unit carrier)
    {
        Unit unit = NewUnit(carrier.Owner, def, carrier.Cell);
        unit.CarrierId = carrier.Id;
        (unit.X, unit.Y) = (unit.PreviousX, unit.PreviousY) = (carrier.X, carrier.Y);
        return unit;
    }

    private Unit NewUnit(int seat, UnitDef def, int cell)
    {
        int health = Math.Max(1, WorldMath.Percent(def.Health, World.Players[seat].Faction.HealthPercent));
        var unit = new Unit
        {
            Id = World.NextId++,
            TypeIndex = def.Index,
            Owner = seat,
            TrueOwner = seat,
            Health = health,
            MaxHealth = health,
            Facing = WorldMath.FullTurn / 4,
            TurretFacing = WorldMath.FullTurn / 4,
            Cell = cell,
            GuardCell = cell,
        };
        unit.Bind(Data);
        World.Add(unit);
        return unit;
    }

    /// <summary>Adds a finished building without checking the placement rules.</summary>
    internal Building SpawnBuilding(int seat, BuildingDef def, int tileX, int tileY, bool withFoundation)
    {
        int unsupported = 0;
        for (int y = tileY; y < tileY + def.Height; y++)
        {
            for (int x = tileX; x < tileX + def.Width; x++)
            {
                int cell = World.CellOf(x, y);
                World.Trench[cell] = 0;
                if (withFoundation)
                {
                    World.Foundation[cell] = 1;
                }
                else if (World.Foundation[cell] == 0)
                {
                    unsupported++;
                }
            }
        }
        var building = new Building
        {
            Id = World.NextId++,
            TypeIndex = def.Index,
            Owner = seat,
            Health = def.Health,
            MaxHealth = def.Health,
            TileX = tileX,
            TileY = tileY,
            UnsupportedTiles = def.NeedsFoundation ? unsupported : 0,
            Primary = !World.Buildings.Any(other => other.Owner == seat && other.TypeIndex == def.Index && !other.IsDead),
            RallyCell = Production.RallyOf(seat, def.Index),
            PlacedTick = World.Tick,
            TurretFacing = WorldMath.FullTurn / 4,
        };
        building.Bind(Data);
        World.Add(building);
        Movement.TerrainChanged();
        return building;
    }

    /// <summary>Takes a unit out of the match without counting it as lost, for example when it deploys.</summary>
    internal static void Consume(Unit unit) => unit.Health = 0;

    private void RemoveDead()
    {
        bool buildingsChanged = false;
        foreach (Unit unit in World.Units)
        {
            if (unit.IsDead)
            {
                Movement.Release(unit);
            }
        }
        foreach (Building building in World.Buildings)
        {
            buildingsChanged |= building.IsDead;
        }
        World.RemoveDead();
        if (buildingsChanged)
        {
            Movement.TerrainChanged();
        }
    }
}
