using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>Harvesters work by themselves. This helps the idle ones and calls back those in danger.</summary>
internal sealed class HarvesterManager(Situation situation, Orders orders)
{
    private const int SafeTilesFromBase = 8;

    public void Run()
    {
        List<TilePoint> claimed = [.. situation.Harvesters
            .Where(harvester => harvester.HarvestCell >= 0)
            .Select(harvester => situation.TileOf(harvester.HarvestCell))];
        foreach (Unit harvester in situation.Harvesters)
        {
            TilePoint tile = situation.TileOf(harvester);
            if (situation.SurfacingBeastAt(tile) is { } beast)
            {
                Dodge(harvester, tile, beast);
            }
            else if (IsInDanger(tile))
            {
                Withdraw(harvester);
            }
            else if (harvester.Order == UnitOrder.Idle && FindField(claimed) is { } field)
            {
                orders.Send(CommandType.Harvest, harvester, field);
                claimed.Add(field);
            }
        }
    }

    private bool IsInDanger(TilePoint tile)
    {
        World world = situation.World;
        bool onRock = world.Terrain[situation.CellOf(tile)] == Terrain.Rock;
        return Situation.Distance(tile, situation.Base) > SafeTilesFromBase
            && ((!onRock && situation.IsBeastNear(tile)) || (situation.Profile.RetreatPercent > 0 && situation.IsDangerous(tile)));
    }

    /// <summary>
    /// The Maw needs a moment to surface, and misses whoever leaves the spot in time. How often that
    /// works depends on how quickly this opponent thinks.
    /// </summary>
    private void Dodge(Unit harvester, TilePoint tile, TilePoint beast)
    {
        if (harvester.Order == UnitOrder.Move)
        {
            return;
        }
        // Straight ahead is quickest, as heavy vehicles turn slowly.
        TilePoint best = situation.Base;
        int bestScore = int.MinValue;
        for (int angle = 0; angle < WorldMath.FullTurn; angle += WorldMath.FullTurn / 8)
        {
            TilePoint goal = situation.Clamp(tile.X + 5 * WorldMath.Cos(angle) / 1024, tile.Y + 5 * WorldMath.Sin(angle) / 1024);
            int score = 100 * Situation.Distance(goal, beast) - Math.Abs(WorldMath.AngleDelta(harvester.Facing, angle));
            if (score > bestScore && situation.Rules.CanEnter(harvester.Def, goal.X, goal.Y))
            {
                best = goal;
                bestScore = score;
            }
        }
        orders.Send(CommandType.Move, harvester, best);
    }

    private void Withdraw(Unit harvester)
    {
        if (harvester.Cargo > 0)
        {
            // Asking again would make it stop and think each time.
            if (harvester.HarvestPhase is not (HarvestPhase.ToRefinery or HarvestPhase.Unloading))
            {
                orders.Send(CommandType.ReturnCargo, harvester);
            }
        }
        else if (harvester.Order != UnitOrder.Move)
        {
            orders.Send(CommandType.Move, harvester, situation.Base);
        }
    }

    /// <summary>The nearest safe crystal, a little away from the other harvesters.</summary>
    private TilePoint? FindField(List<TilePoint> claimed)
    {
        TilePoint? best = null;
        (int, uint) bestScore = (int.MaxValue, 0);
        for (int cell = 0; cell < situation.World.CellCount; cell++)
        {
            if (!situation.IsKnownCrystal(cell))
            {
                continue;
            }
            TilePoint tile = situation.TileOf(cell);
            (int Distance, uint) score = (Situation.Distance(tile, situation.Base), situation.Lot(tile));
            if (score.CompareTo(bestScore) >= 0)
            {
                continue;
            }
            score.Distance += 4 * claimed.Count(other => Situation.Distance(tile, other) <= 1);
            if (score.CompareTo(bestScore) < 0 && !situation.IsDangerous(tile) && !situation.IsBeastNear(tile))
            {
                best = tile;
                bestScore = score;
            }
        }
        return best;
    }
}
