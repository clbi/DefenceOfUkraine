using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>
/// Starts a match from the command line, for development:
/// <c>godot --path game -- --skirmish [--game id] [--map id] [--ais 0-3] [--faction id] [--watch]</c>.
/// </summary>
public static class Skirmish
{
    public static bool IsRequested(string[] args) => args.Contains("--skirmish");

    public static IMatchSession Create(GameContent content, string[] args)
    {
        MapData map = Option(args, "--map") is { } id ? content.Map(id) : content.Maps.First(item => item.MaxPlayers == 4);
        bool watch = args.Contains("--watch");
        int opponents = int.TryParse(Option(args, "--ais"), out int wanted) ? wanted : 1;
        var settings = new MatchSettings
        {
            Seed = (ulong)System.Random.Shared.NextInt64(),
            MapId = map.Id,
            StartingCredits = content.Data.Rules.Economy.DefaultStartingCredits,
        };
        int seats = Math.Clamp(opponents + 1, 1, map.MaxPlayers);
        for (int seat = 0; seat < seats; seat++)
        {
            bool human = seat == 0 && !watch;
            settings.Seats[seat] = new SeatSettings
            {
                Controller = human ? Controller.Human : Controller.AiNormal,
                Name = $"Player {seat + 1}",
                Faction = seat % content.Data.Factions.Count,
                Team = seat,
                Color = seat,
                StartPosition = seat,
            };
        }
        if (Option(args, "--faction") is { } faction)
        {
            settings.Seats[0].Faction = content.Data.Faction(faction).Index;
        }
        Sides.Arrange(settings, map, content.Data);
        return new LocalSession(new Simulation.Simulation(content.Data, map, settings), watch ? -1 : 0);
    }

    public static string? Option(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
