using System.Diagnostics;
using Sandbreaker.Simulation;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

// Plays matches between computer opponents without graphics.
//
//   --game <id>         sandbreaker (default) or ukraine
//   --map <id>          map file name without .json (default: every map in turn)
//   --matches <n>       number of matches, each with its own seed (default 1)
//   --seed <n>          first seed (default 1)
//   --minutes <n>       game time limit per match (default 90)
//   --level <easy|normal|hard>, or a comma list with one level per seat
//   --factions <a,b,..> faction ids per seat (default: rotates with the seed)
//   --teams <0,0,1,1>   team per seat (default: free for all, or by faction where the game says so)
//   --credits <n>       starting credits
//   --verify            run every match twice in step and compare the state every tick
//   --quiet             only the summary
//   --army              also list how many units of each type the factions built per seat
//   --stress <n>        instead of matches: n units per map marching and fighting, to time the steps

var options = ParseOptions(args);
string root = FindRoot();
string dataFolder = Path.Combine(root, "game/data", Text("game", "sandbreaker") is "sandbreaker" ? "" : Text("game", ""));
GameData data = GameData.LoadFromDirectory(Path.Combine(dataFolder, "balance"));
string mapFolder = Path.Combine(dataFolder, "maps");
string[] mapIds = options.TryGetValue("map", out string? mapOption)
    ? mapOption.Split(',')
    : [.. Directory.GetFiles(mapFolder, "*.json").Select(file => Path.GetFileNameWithoutExtension(file)).Order(StringComparer.Ordinal)];
MapData[] maps = [.. mapIds.Select(id => MapData.Parse(File.ReadAllText(Path.Combine(mapFolder, id + ".json"))))];
int matches = Number("matches", 1), firstSeed = Number("seed", 1), limit = Number("minutes", 90) * 60 * WorldMath.TicksPerSecond;
bool verify = options.ContainsKey("verify"), quiet = options.ContainsKey("quiet");

if (options.ContainsKey("stress"))
{
    Stress.Run(data, maps[0], MakeSettings(maps[0], (ulong)firstSeed), Number("stress", 600));
    return 0;
}

var results = new MatchResult?[matches * maps.Length];
int failures = 0;
// Matches are independent of each other, so they can run side by side.
Parallel.For(0, results.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, index =>
{
    MapData map = maps[index % maps.Length];
    ulong seed = (ulong)(firstSeed + index / maps.Length);
    try
    {
        MatchResult result = Play(map, seed);
        results[index] = result;
        if (!quiet)
        {
            lock (results)
            {
                Print(map, seed, result);
            }
        }
    }
    catch (Exception error)
    {
        Interlocked.Increment(ref failures);
        lock (results)
        {
            Console.WriteLine($"FAILED {map.Id} seed {seed}: {error}");
        }
    }
});

MatchResult[] played = [.. results.OfType<MatchResult>()];
if (played.Length > 0)
{
    MatchResult[] finished = [.. played.Where(result => result.Finished)];
    Console.WriteLine($"\n{played.Length} matches, {finished.Length} finished within the limit, {failures} failed.");
    if (finished.Length > 0)
    {
        double[] minutes = [.. finished.Select(result => result.Minutes).Order()];
        Console.WriteLine($"Length in minutes: min {minutes[0]:0.0}, median {minutes[minutes.Length / 2]:0.0}, max {minutes[^1]:0.0}");
        foreach (FactionDef faction in data.Factions)
        {
            int seats = finished.Sum(result => result.Factions.Count(f => f == faction.Index));
            int wins = finished.Sum(result => result.WinningFactions.Count(f => f == faction.Index));
            Console.WriteLine($"  {faction.Id,-10} won {wins} of {seats} seats");
        }
        for (int seat = 0; seat < MatchSettings.SeatCount; seat++)
        {
            Console.WriteLine($"  seat {seat} won {finished.Count(result => result.WinningSeats.Contains(seat))}");
        }
    }
    if (options.ContainsKey("army"))
    {
        foreach (FactionDef faction in data.Factions)
        {
            int seats = Math.Max(1, played.Sum(result => result.Factions.Count(f => f == faction.Index)));
            IEnumerable<string> counts = data.Units
                .Select(unit => (unit.Id, Count: played.Sum(result => result.Built[faction.Index, unit.Index])))
                .Where(item => item.Count > 0)
                .Select(item => $"{item.Id} {(double)item.Count / seats:0.0}");
            Console.WriteLine($"  {faction.Id} built per seat: {string.Join(", ", counts)}");
        }
    }
    Console.WriteLine($"Slowest step {played.Max(result => result.SlowestStepMs):0.0} ms, average {played.Average(result => result.AverageStepMs):0.00} ms, most units {played.Max(result => result.MostUnits)}");
}
return failures == 0 ? 0 : 1;

MatchResult Play(MapData map, ulong seed)
{
    MatchSettings settings = MakeSettings(map, seed);
    var sim = new Simulation(data, map, settings);
    Simulation? twin = verify ? new Simulation(data, map, settings) : null;
    var step = new Stopwatch();
    double slowest = 0;
    int mostUnits = 0;
    int[,] built = new int[data.Factions.Count, data.Units.Count];
    while (!sim.World.Finished && sim.World.Tick < limit)
    {
        TimeSpan before = step.Elapsed;
        step.Start();
        sim.Step([]);
        step.Stop();
        slowest = Math.Max(slowest, (step.Elapsed - before).TotalMilliseconds);
        mostUnits = Math.Max(mostUnits, sim.World.Units.Count);
        foreach (SimEvent ready in sim.Events.Where(e => e.Type == SimEventType.UnitReady && e.EntityId != 0))
        {
            built[sim.World.Players[ready.Seat].FactionIndex, ready.TypeIndex]++;
        }
        if (twin is not null)
        {
            twin.Step([]);
            if (sim.Checksum() != twin.Checksum())
            {
                throw new InvalidOperationException($"The two runs differ at tick {sim.World.Tick}: {FirstDifference(sim, twin)}");
            }
        }
    }
    Player[] winners = [.. sim.World.Players.Where(p => sim.World.Finished && p.IsActive && p.Team == sim.World.WinningTeam)];
    return new MatchResult(sim, sim.World.Finished, sim.World.Tick / (60.0 * WorldMath.TicksPerSecond),
        [.. winners.Select(p => p.Seat)], [.. winners.Select(p => p.FactionIndex)],
        [.. sim.World.Players.Where(p => p.IsActive).Select(p => p.FactionIndex)],
        slowest, step.Elapsed.TotalMilliseconds / Math.Max(1, sim.World.Tick), mostUnits, built);
}

MatchSettings MakeSettings(MapData map, ulong seed)
{
    string[] levels = Text("level", "normal").Split(',');
    string[]? factions = options.TryGetValue("factions", out string? f) ? f.Split(',') : null;
    int[]? teams = options.TryGetValue("teams", out string? t) ? [.. t.Split(',').Select(int.Parse)] : null;
    var settings = new MatchSettings
    {
        Seed = seed, MapId = map.Id, StartingCredits = Number("credits", data.Rules.Economy.DefaultStartingCredits),
    };
    for (int seat = 0; seat < map.MaxPlayers; seat++)
    {
        settings.Seats[seat] = new SeatSettings
        {
            Controller = levels[seat % levels.Length] switch
            {
                "easy" => Controller.AiEasy,
                "hard" => Controller.AiHard,
                _ => Controller.AiNormal,
            },
            Name = $"AI {seat}",
            Faction = factions is null ? (int)((ulong)seat + seed) % data.Factions.Count : data.Faction(factions[seat % factions.Length]).Index,
            Team = teams?[seat % teams.Length] ?? seat,
            Color = seat,
            StartPosition = seat,
        };
    }
    Sides.Arrange(settings, map, data);
    return settings;
}

void Print(MapData map, ulong seed, MatchResult result)
{
    Console.WriteLine($"{map.Id} seed {seed}: {(result.Finished ? $"won by {string.Join('+', result.WinningSeats)}" : "no winner")} after {result.Minutes:0.0} min");
    foreach (Player player in result.Sim.World.Players.Where(p => p.IsActive))
    {
        PlayerStats stats = player.Stats;
        Console.WriteLine($"  {player.Seat} {player.Faction.Id,-10} {(player.Eliminated ? "out " : "alive")} harvested {stats.CreditsHarvested,6}  built {stats.UnitsBuilt,3}/{stats.BuildingsBuilt,2}  "
            + $"lost {stats.UnitsLost,3}/{stats.BuildingsLost,2}  killed {stats.UnitsKilled,3}/{stats.BuildingsDestroyed,2}  credits {player.Credits}");
    }
}

static string FirstDifference(Simulation a, Simulation b)
{
    string[] left = a.Dump().Split('\n'), right = b.Dump().Split('\n');
    for (int i = 0; i < Math.Min(left.Length, right.Length); i++)
    {
        if (left[i] != right[i])
        {
            return $"line {i}: {left[i]} / {right[i]}";
        }
    }
    return "different length";
}

string Text(string name, string fallback) => options.GetValueOrDefault(name, fallback);
int Number(string name, int fallback) => options.TryGetValue(name, out string? value) ? int.Parse(value) : fallback;

static Dictionary<string, string> ParseOptions(string[] args)
{
    var parsed = new Dictionary<string, string>();
    for (int i = 0; i < args.Length; i++)
    {
        string name = args[i].TrimStart('-');
        parsed[name] = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal) ? args[++i] : "";
    }
    return parsed;
}

static string FindRoot()
{
    string? folder = AppContext.BaseDirectory;
    while (folder is not null && !File.Exists(Path.Combine(folder, "Sandbreaker.sln")))
    {
        folder = Path.GetDirectoryName(folder);
    }
    return folder ?? throw new DirectoryNotFoundException("Run this from inside the repository.");
}

internal sealed record MatchResult(Simulation Sim, bool Finished, double Minutes, int[] WinningSeats, int[] WinningFactions,
    int[] Factions, double SlowestStepMs, double AverageStepMs, int MostUnits, int[,] Built);
