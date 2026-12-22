using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>
/// Digs one trench across the way to the enemies and lets the infantry that waits at home stand in it.
/// The soldiers still belong to the home guard, so the next wave takes them along.
/// </summary>
internal sealed class Entrenchment
{
    private const int NearestTiles = 11;
    private const int FurthestTiles = 14;
    /// <summary>A shorter trench is not worth an engineer.</summary>
    private const int FewestTiles = 5;
    private const int SoldiersPerTile = 2;
    /// <summary>Soldiers let an enemy this far beyond their range come to them.</summary>
    private const int PatienceTiles = 3;

    private readonly Situation _situation;
    private readonly List<int> _site;

    public Entrenchment(Situation situation)
    {
        _situation = situation;
        _site = situation.Profile.DigsTrenches && situation.Data.Rules.Trenches is not null && !IsLate
            ? FindSite() : [];
    }

    /// <summary>Late in the match everyone attacks, and nobody sits in a trench any more.</summary>
    private bool IsLate => _situation.Tick >= AiProfile.LateGameTick;

    /// <summary>There is something left to dig.</summary>
    public bool HasWork => _site.Any(_situation.Rules.CanDig);

    /// <summary>
    /// The tiles of the trench. Finished tiles count as good ground, so the answer stays the same once
    /// digging has begun.
    /// </summary>
    private List<int> FindSite()
    {
        TilePoint from = _situation.Base, front = new SitePlanner(_situation).Front();
        int x = front.X - from.X, y = front.Y - from.Y;
        int length = Situation.Distance(from, front);
        if (length == 0)
        {
            return [];
        }
        int steps = _situation.Data.Rules.Trenches!.MaxTiles - 1, across = Math.Abs(x) + Math.Abs(y);
        for (int reach = NearestTiles; reach <= FurthestTiles; reach++)
        {
            int middleX = from.X + x * reach / length, middleY = from.Y + y * reach / length;
            int startX = middleX + y * steps / (2 * across), startY = middleY - x * steps / (2 * across);
            TilePoint start = _situation.Clamp(startX, startY);
            TilePoint end = _situation.Clamp(startX - y * steps / across, startY + x * steps / across);
            List<int> usable = [.. _situation.Rules.TrenchLine(_situation.CellOf(start), _situation.CellOf(end))
                .Where(cell => _situation.IsExplored(_situation.TileOf(cell)) && (_situation.Rules.CanDig(cell) || _situation.Rules.IsTrench(cell)))];
            if (usable.Count >= FewestTiles)
            {
                return usable;
            }
        }
        return [];
    }

    public void Dig(Orders orders)
    {
        if (!HasWork || _situation.Threats.Count > 0 || _situation.Memory.WavePhase == WavePhase.Assault)
        {
            return;
        }
        List<Unit> engineers = [.. _situation.Units.Where(unit => unit.Def.CanCapture && unit.Order == UnitOrder.Idle)];
        orders.Dig(engineers, _situation.TileOf(_site[0]), _site[^1]);
    }

    /// <summary>Sends idle soldiers to where there is room for them.</summary>
    public void Man(Orders orders, IEnumerable<Unit> guards)
    {
        List<int> finished = [.. _site.Where(_situation.Rules.IsTrench)];
        if (finished.Count == 0)
        {
            return;
        }
        List<Unit> soldiers = [.. guards.Where(unit => unit.Def.IsInfantry)];
        int room = SoldiersPerTile * finished.Count - soldiers.Count(_situation.Rules.IsInTrench);
        List<Unit> sent = [.. soldiers.Where(unit => unit.Order == UnitOrder.Idle && !_situation.Rules.IsInTrench(unit)).Take(Math.Max(0, room))];
        orders.Send(CommandType.Move, sent, _situation.TileOf(finished[finished.Count / 2]));
    }

    /// <summary>The soldier fights from the trench rather than going to meet the enemies.</summary>
    public bool ShouldStay(Unit unit)
    {
        if (IsLate || !_situation.Rules.IsInTrench(unit) || unit.Def.WeaponDef is not { } weapon)
        {
            return false;
        }
        int reach = weapon.Range / Core.WorldMath.TileSize + PatienceTiles;
        TilePoint here = _situation.TileOf(unit);
        return _situation.Threats.Any(threat => Situation.Distance(here, _situation.TileOf(threat)) <= reach);
    }
}
