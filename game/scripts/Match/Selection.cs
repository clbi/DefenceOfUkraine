using Godot;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>
/// The selected units or building, and the numbered groups. Several own units can be selected at
/// once, or one of anything else.
/// </summary>
public sealed class Selection(IMatchSession session, Sight sight, Motion motion)
{
    private const float MinPickRadius = 11;
    private readonly Dictionary<int, List<int>> _groups = [];
    private List<int> _ids = [];

    public IReadOnlyList<int> Ids => _ids;

    private World World => session.Simulation.World;

    /// <summary>The selected units that the local player may command.</summary>
    public IEnumerable<Unit> OwnUnits => _ids.Select(World.FindUnit).OfType<Unit>().Where(unit => unit.Owner == session.LocalSeat);

    /// <summary>The selected building, if the local player owns it.</summary>
    public Building? OwnBuilding =>
        _ids.Count == 1 && World.FindBuilding(_ids[0]) is { } building && building.Owner == session.LocalSeat ? building : null;

    public bool Contains(int id) => _ids.Contains(id);

    public void Clear() => _ids = [];

    public void Set(IEnumerable<int> ids) => _ids = [.. ids.Distinct()];

    /// <summary>Adds units to the selection, or takes one away that was already in it.</summary>
    public void Extend(IReadOnlyList<int> ids)
    {
        List<int> own = [.. OwnUnits.Select(unit => unit.Id)];
        if (ids.Count == 1 && own.Remove(ids[0]))
        {
            _ids = own;
            return;
        }
        Set(own.Concat(ids));
    }

    /// <summary>Drops what is dead, lost to another player or out of sight.</summary>
    public void AfterStep()
    {
        _ids.RemoveAll(id =>
            World.FindUnit(id) is { } unit ? unit.IsCarried || !sight.Sees(unit) || (_ids.Count > 1 && unit.Owner != session.LocalSeat)
            : World.FindBuilding(id) is not { } building || !sight.Sees(building));
    }

    /// <summary>The unit under a point, the closest one if there are several. Aircraft are on top.</summary>
    public Unit? UnitAt(Vector2 point)
    {
        Unit? best = null;
        float bestDistance = float.MaxValue;
        foreach (Unit unit in World.Units)
        {
            if (unit.IsCarried || !sight.Sees(unit))
            {
                continue;
            }
            float radius = Math.Max(MinPickRadius, RadiusOf(unit.Def));
            float distance = motion.PositionOf(unit).DistanceTo(point);
            if (distance > radius)
            {
                continue;
            }
            if (unit.Def.IsAircraft)
            {
                distance -= 1000;
            }
            if (distance < bestDistance)
            {
                (best, bestDistance) = (unit, distance);
            }
        }
        return best;
    }

    public Building? BuildingAt(Vector2 point)
    {
        Vector2I tile = Motion.ToTile(point);
        return World.InBounds(tile.X, tile.Y)
            && World.FindBuilding(World.BuildingAt[World.CellOf(tile.X, tile.Y)]) is { } building && sight.Sees(building) ? building : null;
    }

    /// <summary>
    /// Own units inside a dragged box. Harvesters and unarmed aircraft are left to their work when
    /// anything else is in the box. Construction vehicles come along, as every match starts with one
    /// in the middle of the first troops.
    /// </summary>
    public List<int> OwnUnitsIn(Rect2 box)
    {
        List<Unit> units = [.. World.Units.Where(unit =>
            unit.Owner == session.LocalSeat && !unit.IsCarried && box.Grow(4).HasPoint(motion.PositionOf(unit)))];
        if (units.Any(IsTroop))
        {
            units.RemoveAll(unit => !IsTroop(unit));
        }
        return [.. units.Select(unit => unit.Id)];

        static bool IsTroop(Unit unit) => unit.Def.WeaponDef is not null || unit.Def.CanCapture || unit.Def.DeployDef is not null;
    }

    /// <summary>
    /// Own units of the same type in view. Soldiers in a trench are left at their post, unless the
    /// unit stands in one itself. Then it is only those in that trench.
    /// </summary>
    public List<int> SameTypeIn(Unit unit, Rect2 view)
    {
        IReadOnlyList<int> trench = session.Simulation.TrenchAround(unit);
        return [.. World.Units.Where(other =>
            other.Owner == session.LocalSeat && other.TypeIndex == unit.TypeIndex && !other.IsCarried
            && view.HasPoint(motion.PositionOf(other))
            && (session.Simulation.IsInTrench(other) ? trench.Contains(other.Cell) : trench.Count == 0)).Select(other => other.Id)];
    }

    /// <summary>All own units with a weapon, wherever they are. Soldiers in a trench are left at their post.</summary>
    public List<int> Army() =>
        [.. World.Units.Where(unit => unit.Owner == session.LocalSeat && !unit.IsCarried
            && unit.Def.WeaponDef is not null && !session.Simulation.IsInTrench(unit)).Select(unit => unit.Id)];

    public void SaveGroup(int number)
    {
        List<int> own = [.. OwnUnits.Select(unit => unit.Id)];
        if (own.Count == 0 && OwnBuilding is { } building)
        {
            own.Add(building.Id);
        }
        _groups[number] = own;
    }

    /// <summary>The members of a group that are still there.</summary>
    public List<int> Group(int number)
    {
        if (!_groups.TryGetValue(number, out List<int>? ids))
        {
            return [];
        }
        ids.RemoveAll(id => (World.FindUnit(id)?.TrueOwner ?? World.FindBuilding(id)?.Owner) != session.LocalSeat);
        return [.. ids.Where(id => World.FindUnit(id) is not { } unit || unit.Owner == session.LocalSeat)];
    }

    /// <summary>The middle of the selection in world pixels.</summary>
    public Vector2? Center()
    {
        List<Vector2> places = [];
        foreach (int id in _ids)
        {
            if (World.FindUnit(id) is { } unit)
            {
                places.Add(motion.PositionOf(unit));
            }
            else if (World.FindBuilding(id) is { } building)
            {
                places.Add(Motion.ToPixels(building.CenterX, building.CenterY));
            }
        }
        return places.Count == 0 ? null : places.Aggregate((a, b) => a + b) / places.Count;
    }

    /// <summary>About half the length of the vehicle or soldier in the picture.</summary>
    public static float RadiusOf(UnitDef unit)
    {
        Sprite sprite = ArtLibrary.Instance.Units[unit.Id];
        return sprite.Radius > 0 ? sprite.Radius : sprite.Size.X * sprite.Scale * (unit.IsInfantry ? 0.33f : 0.42f);
    }
}
