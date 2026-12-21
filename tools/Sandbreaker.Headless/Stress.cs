using System.Diagnostics;
using Sandbreaker.Simulation;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

/// <summary>Times the simulation with a full load of units that are always on the move.</summary>
internal static class Stress
{
    private static readonly string[] Kinds =
        ["battle_tank", "trooper", "armored_car", "rocket_trooper", "rocket_truck", "harvester", "siege_vehicle", "scout"];

    public static void Run(GameData data, MapData map, MatchSettings settings, int unitCount)
    {
        foreach (SeatSettings seat in settings.Seats)
        {
            seat.Controller = seat.Controller == Controller.Empty ? Controller.Empty : Controller.Human;
        }
        var sim = new Simulation(data, map, settings);
        Player[] players = [.. sim.World.Players.Where(player => player.IsActive)];
        var times = new List<double>();
        for (int tick = 0; tick < 3000; tick++)
        {
            // Losses are replaced, so the load stays the same.
            for (int i = sim.World.Units.Count; i < unitCount; i++)
            {
                Player player = players[i % players.Length];
                TilePoint start = map.StartPositions[player.Seat];
                sim.SpawnUnit(player.Seat, data.Unit(Kinds[i / players.Length % Kinds.Length]), sim.World.CellOf(start.X, start.Y), 40);
            }
            var commands = new List<GameCommand>();
            if (tick % 200 == 0)
            {
                foreach (Player player in players)
                {
                    TilePoint goal = map.StartPositions[(player.Seat + 1 + tick / 200) % players.Length];
                    commands.Add(GameCommand.Units(CommandType.AttackMove, player.Seat,
                        sim.World.Units.Where(u => u.Owner == player.Seat && !u.Def.IsHarvester).Select(u => u.Id), goal.X, goal.Y));
                    commands.Add(GameCommand.Units(CommandType.Harvest, player.Seat,
                        sim.World.Units.Where(u => u.Owner == player.Seat && u.Def.IsHarvester).Select(u => u.Id), map.Width / 2, map.Height / 2));
                }
            }
            long started = Stopwatch.GetTimestamp();
            sim.Step(commands);
            times.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
        times.Sort();
        Console.WriteLine($"{map.Id}: {sim.World.Units.Count} units. Step in ms: median {times[times.Count / 2]:0.00}, "
            + $"99 % {times[times.Count * 99 / 100]:0.00}, max {times[^1]:0.00}. One step may take 50 ms, one frame 16.7 ms.");
        long hash = Stopwatch.GetTimestamp();
        sim.Checksum();
        Console.WriteLine($"Checksum {Stopwatch.GetElapsedTime(hash).TotalMilliseconds:0.00} ms");
    }
}
