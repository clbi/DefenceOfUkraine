using Sandbreaker.Simulation.Commands;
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
            if (situation.Profile.RetreatPercent > 0 && IsInDanger(tile))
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
            && ((!onRock && situation.IsBeastNear(tile)) || situation.IsDangerous(tile));
    }

    private void Withdraw(Unit harvester)
    {
        if (harvester.Cargo > 0)
        {
            if (harvester.Order != UnitOrder.ReturnCargo)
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
        int bestScore = int.MaxValue;
        for (int cell = 0; cell < situation.World.CellCount; cell++)
        {
            if (!situation.IsKnownCrystal(cell))
            {
                continue;
            }
            TilePoint tile = situation.TileOf(cell);
            int score = Situation.Distance(tile, situation.Base);
            if (score >= bestScore)
            {
                continue;
            }
            score += 4 * claimed.Count(other => Situation.Distance(tile, other) <= 1);
            if (score < bestScore && !situation.IsDangerous(tile) && !situation.IsBeastNear(tile))
            {
                best = tile;
                bestScore = score;
            }
        }
        return best;
    }
}
