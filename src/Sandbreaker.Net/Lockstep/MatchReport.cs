using System.Text.Json;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net;

/// <summary>
/// What a match was like, for the statistics of the relay server: the map, the sides, the units
/// built and how it ended. Never names or anything else about the players. server/matches.go reads it.
/// </summary>
/// <param name="End">Empty when the match starts, then won, draw, left or desync.</param>
public sealed record MatchReport(
    int Seconds, string Game, string Version, string Map, int Speed, string End, IReadOnlyList<MatchReport.Seat> Seats)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public sealed record Seat(string Who, string Faction, int Team, bool Won, IReadOnlyDictionary<string, int> Units);

    public byte[] ToBytes() => JsonSerializer.SerializeToUtf8Bytes(this, Options);
}

/// <summary>Follows a match on the host and tells the transport when it starts and ends.</summary>
internal sealed class MatchReporter
{
    private readonly GameContext _context;
    private readonly MatchSettings _settings;
    private readonly Simulation.Simulation _simulation;
    private readonly ITransport _transport;

    /// <summary>Units built, by seat and unit definition index.</summary>
    private readonly int[,] _built;
    private bool _done;

    public MatchReporter(GameContext context, MatchSettings settings, Simulation.Simulation simulation, ITransport transport)
    {
        _context = context;
        _settings = settings;
        _simulation = simulation;
        _transport = transport;
        _built = new int[MatchSettings.SeatCount, context.Data.Units.Count];
        _transport.Report(Describe(""));
    }

    /// <summary>Call after every step.</summary>
    public void AfterStep()
    {
        foreach (SimEvent item in _simulation.Events)
        {
            // Without a unit it is the free squad of a palace.
            if (item.Type is SimEventType.UnitReady or SimEventType.DeliveryArrived && item.EntityId != 0)
            {
                _built[item.Seat, item.TypeIndex]++;
            }
        }
        if (_simulation.World.Finished)
        {
            Finish(_simulation.World.WinningTeam >= 0 ? "won" : "draw");
        }
    }

    /// <summary>Only the first call counts.</summary>
    public void Finish(string end)
    {
        if (!_done)
        {
            _done = true;
            _transport.Report(Describe(end));
        }
    }

    private MatchReport Describe(string end)
    {
        World world = _simulation.World;
        var seats = new List<MatchReport.Seat>();
        for (int seat = 0; seat < MatchSettings.SeatCount; seat++)
        {
            // The settings, because a computer may have taken over for a player who left.
            string? who = _settings.Seats[seat].Controller switch
            {
                Controller.Human => "human",
                Controller.AiEasy => "easy",
                Controller.AiNormal => "normal",
                Controller.AiHard => "hard",
                _ => null,
            };
            if (who is null)
            {
                continue;
            }
            Player player = world.Players[seat];
            seats.Add(new MatchReport.Seat(who, player.Faction.Id, player.Team, end == "won" && player.Team == world.WinningTeam,
                _context.Data.Units.Where(unit => _built[seat, unit.Index] > 0)
                    .ToDictionary(unit => unit.Id, unit => _built[seat, unit.Index])));
        }
        return new MatchReport(
            (int)(world.Tick * StepClock.SecondsPerStep(_settings)), _context.Game, _context.Version, _simulation.Map.Id,
            _settings.GameSpeedPercent, end, seats);
    }
}
