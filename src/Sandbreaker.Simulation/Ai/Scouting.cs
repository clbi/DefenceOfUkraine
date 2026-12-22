using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>Sends scouts to the enemy start positions, and then wherever the map is dark.</summary>
internal sealed class Scouting(Situation situation, Orders orders)
{
    public void Run()
    {
        List<TilePoint> starts = [.. situation.Enemies()
            .Select(enemy => situation.StartOf(enemy.Seat))
            .OfType<TilePoint>()
            .Where(start => !situation.IsExplored(start))
            .OrderBy(start => Situation.Distance(situation.Base, start))];
        foreach (Unit scout in situation.Units)
        {
            if (scout.Def.Kind != Ids.Scout || scout.Order != UnitOrder.Idle)
            {
                continue;
            }
            TilePoint goal;
            if (starts.Count > 0)
            {
                goal = starts[0];
                starts.RemoveAt(0);
            }
            else if (situation.Profile.Experienced || situation.Memory.Buildings.Count == 0)
            {
                goal = situation.RandomSearchTile();
            }
            else
            {
                continue;
            }
            orders.Send(CommandType.Move, scout, goal);
        }
    }
}
