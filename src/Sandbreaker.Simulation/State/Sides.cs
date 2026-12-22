using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Simulation.State;

/// <summary>
/// Teams and start positions in a game where the faction decides the side (<see cref="TeamRules.ByFaction"/>).
/// In other games nothing here changes anything. Used before a match by lobbies and other setups.
/// </summary>
public static class Sides
{
    /// <summary>
    /// Puts everyone in the team of their faction and on that faction's part of the map. Seats that
    /// already stand right keep their place, so this can run after every change.
    /// </summary>
    public static void Arrange(MatchSettings settings, MapData map, GameData data)
    {
        if (!data.Rules.Teams.ByFaction)
        {
            return;
        }
        int perSide = map.MaxPlayers / data.Factions.Count;
        var taken = new bool[Math.Max(MatchSettings.SeatCount, map.MaxPlayers)];
        var homeless = new List<SeatSettings>();
        foreach (SeatSettings seat in settings.Seats.Where(seat => seat.Controller != Controller.Empty))
        {
            seat.Team = seat.Faction;
            bool isHome = seat.StartPosition < map.MaxPlayers && seat.StartPosition / Math.Max(1, perSide) == seat.Faction;
            if (isHome && !taken[seat.StartPosition])
            {
                taken[seat.StartPosition] = true;
            }
            else
            {
                homeless.Add(seat);
            }
        }
        foreach (SeatSettings seat in homeless)
        {
            // A side with too many players spills over, which the setup reports as a problem.
            int home = Enumerable.Range(seat.Faction * perSide, perSide).FirstOrDefault(position => !taken[position], -1);
            Take(seat, home >= 0 ? home : Array.IndexOf(taken, false));
        }
        foreach (SeatSettings seat in settings.Seats.Where(seat => seat.Controller == Controller.Empty))
        {
            Take(seat, Array.IndexOf(taken, false));
        }

        void Take(SeatSettings seat, int position)
        {
            seat.StartPosition = position;
            taken[position] = true;
        }
    }

    /// <summary>Gives someone who has just taken a seat the side that needs them most.</summary>
    public static void Join(MatchSettings settings, int seat, GameData data)
    {
        if (data.Rules.Teams.ByFaction)
        {
            settings.Seats[seat].Faction = Enumerable.Range(0, data.Factions.Count).MinBy(faction =>
                settings.Seats.Where((other, index) => index != seat && other.Controller != Controller.Empty && other.Faction == faction).Count());
        }
    }

    public static bool IsAnyTooLarge(MatchSettings settings, TeamRules rules) => settings.Seats
        .Where(seat => seat.Controller != Controller.Empty).GroupBy(seat => seat.Team).Any(team => team.Count() > rules.MaxSize);
}
