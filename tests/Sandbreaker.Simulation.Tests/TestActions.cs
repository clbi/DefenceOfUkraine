using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

/// <summary>Short ways to set up a situation and give orders.</summary>
internal static class TestActions
{
    /// <summary>A match without start units, so that each test adds exactly what it needs.</summary>
    public static Simulation Empty(MapData? map = null, MatchSettings? settings = null)
    {
        Simulation sim = TestWorld.Create(map, settings);
        foreach (Unit unit in sim.World.Units.ToList())
        {
            Simulation.Consume(unit);
        }
        sim.World.RemoveDead();
        sim.Movement.Rebuild();
        // A crawler in a corner keeps each player in the match.
        foreach (Player player in sim.World.Players.Where(player => player.IsActive))
        {
            sim.Unit(player.Seat, "base_crawler", player.Seat % 2 * (sim.World.Width - 1), player.Seat / 2 * (sim.World.Height - 1));
        }
        sim.Step([]);
        return sim;
    }

    public static Unit Unit(this Simulation sim, int seat, string id, int x, int y) =>
        sim.SpawnUnit(seat, sim.Data.Unit(id), sim.World.CellOf(x, y))!;

    public static Building Building(this Simulation sim, int seat, string id, int x, int y, bool foundation = true)
    {
        Building building = sim.SpawnBuilding(seat, sim.Data.Building(id), x, y, foundation);
        sim.Economy.UpdateTotals();
        return building;
    }

    public static bool Do(this Simulation sim, GameCommand command)
    {
        sim.Step([command]);
        return !sim.Events.Any(e => e.Type == SimEventType.CommandRejected && e.Seat == command.Seat && e.TypeIndex == (int)command.Type);
    }

    public static bool Order(this Simulation sim, CommandType type, Unit unit, int x = 0, int y = 0, int target = 0) =>
        sim.Do(GameCommand.Units(type, unit.Owner, [unit.Id], x, y, target));

    public static bool QueueUnit(this Simulation sim, int seat, string id) =>
        sim.Do(GameCommand.Production(CommandType.QueueUnit, seat, sim.Data.Unit(id).Index));

    public static bool QueueBuilding(this Simulation sim, int seat, string id) =>
        sim.Do(GameCommand.Production(CommandType.QueueBuilding, seat, sim.Data.Building(id).Index));

    public static bool Place(this Simulation sim, int seat, string id, int x, int y) =>
        sim.Do(GameCommand.Production(CommandType.PlaceBuilding, seat, sim.Data.Building(id).Index, x, y));

    /// <summary>Runs until the condition holds. Fails after the limit.</summary>
    public static int RunUntil(this Simulation sim, Func<bool> condition, int limit)
    {
        for (int tick = 0; tick < limit; tick++)
        {
            if (condition())
            {
                return tick;
            }
            sim.Step([]);
        }
        Assert.True(condition(), $"Did not happen within {limit} ticks.");
        return limit;
    }

    public static (int X, int Y) Tile(this Unit unit, Simulation sim) => (sim.World.CellX(unit.Cell), sim.World.CellY(unit.Cell));

    public static int TilesApart(Unit a, Unit b) => WorldMath.Distance(a.X, a.Y, b.X, b.Y) / WorldMath.TileSize;
}
