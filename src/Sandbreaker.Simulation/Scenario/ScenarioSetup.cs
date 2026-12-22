using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Scenario;

/// <summary>Turns a mission into match settings, and into the bases and units a match starts with.</summary>
public static class ScenarioSetup
{
    /// <summary>How far from its place a building may end up when the ground there is taken.</summary>
    private const int MaxPlacementRadius = 24;
    private const int SpawnRadius = 12;

    private const int NeutralColor = 2;

    private const int AllyColor = 3;

    /// <summary>Every faction keeps its color through all campaigns.</summary>
    public static int ColorOf(string faction) => faction switch
    {
        "halcyon" or "ukraine" => 0,
        "korrath" or "russia" => 1,
        _ => 3,
    };

    private static int ColorOf(Mission mission, int seat)
    {
        MissionSeat def = mission.Def.Seats[seat], human = mission.Def.Seats[0];
        return def.Controller == MissionController.Neutral ? NeutralColor
            : seat > 0 && def.Team == human.Team && def.Faction == human.Faction ? AllyColor
            : ColorOf(def.Faction);
    }

    /// <summary>Lobby settings for a mission. The rest of the mission is read by the simulation.</summary>
    public static MatchSettings Settings(Mission mission, GameData data, ulong seed, string playerName, int bonusCredits, int gameSpeedPercent = 100)
    {
        var settings = new MatchSettings
        {
            Seed = seed,
            MapId = mission.Region.Map,
            MissionId = mission.Key,
            SandBeastEnabled = mission.Def.Maw,
            GameSpeedPercent = gameSpeedPercent,
        };
        for (int seat = 0; seat < mission.Def.Seats.Count; seat++)
        {
            MissionSeat def = mission.Def.Seats[seat];
            settings.Seats[seat] = new SeatSettings
            {
                Controller = def.Controller switch
                {
                    MissionController.Human => Controller.Human,
                    MissionController.Neutral => Controller.Empty,
                    MissionController.AiNormal => Controller.AiNormal,
                    MissionController.AiHard => Controller.AiHard,
                    _ => Controller.AiEasy,
                },
                Name = seat == 0 ? playerName : "",
                Faction = data.Faction(def.Faction).Index,
                Team = def.Team,
                Color = ColorOf(mission, seat),
                Credits = def.Credits + def.CreditsIfLeft * mission.Left + (seat == 0 ? bonusCredits : 0),
            };
        }
        return settings;
    }

    internal static void Build(Simulation sim, Mission mission)
    {
        ScenarioState state = sim.World.Scenario;
        for (int seat = 0; seat < sim.World.Players.Length; seat++)
        {
            MissionSeat? def = seat < mission.Def.Seats.Count ? mission.Def.Seats[seat] : null;
            state.Passive.Add(def?.Controller == MissionController.Passive ? 1 : 0);
            state.HasHadBase.Add(0);
            state.ReliefTick.Add(0);
            state.PalaceLocked.Add(def?.PalaceLocked == true ? 1 : 0);
        }
        foreach (MissionObjective _ in mission.Def.Objectives)
        {
            state.Objectives.Add(new ObjectiveState());
        }
        state.Fired.AddRange(mission.Def.Triggers.Select(_ => 0));
        state.WavesSent.AddRange(mission.Def.Waves.Select(_ => 0));

        // All buildings first, so that no unit stands where a building should be.
        for (int seat = 0; seat < mission.Def.Seats.Count; seat++)
        {
            PlaceBuildings(sim, mission, seat);
        }
        for (int seat = 0; seat < mission.Def.Seats.Count; seat++)
        {
            MissionSeat def = mission.Def.Seats[seat];
            foreach (MissionUnits units in def.Units)
            {
                SpawnUnits(sim, mission, seat, units);
            }
            Player player = sim.World.Players[seat];
            player.Stats.CreditsHarvested = def.DeliveredIfLeft * mission.Left;
            AllowTechnology(sim.Data, mission, def.Faction, player);
        }
        AddCounters(sim, mission);
    }

    private static void AllowTechnology(GameData data, Mission mission, string faction, Player player)
    {
        var ids = mission.Technology(faction).ToHashSet();
        player.AllowedUnits.AddRange(data.Units.Where(unit => ids.Contains(unit.Id)).Select(unit => unit.Index));
        player.AllowedBuildings.AddRange(data.Buildings.Where(building => ids.Contains(building.Id)).Select(building => building.Index));
    }

    private static void PlaceBuildings(Simulation sim, Mission mission, int seat)
    {
        MissionSeat def = mission.Def.Seats[seat];
        IEnumerable<MissionBuildings> all = def.Base.Length == 0
            ? def.Buildings
            : mission.BaseBuildings(def.Base).Select(id => new MissionBuildings { Building = id }).Concat(def.Buildings);
        foreach (MissionBuildings entry in all)
        {
            BuildingDef type = sim.Data.Building(entry.Building);
            TilePoint at = mission.Point(entry.At.Length > 0 ? entry.At : def.Start);
            if (entry.To.Length > 0)
            {
                PlaceLine(sim, mission, seat, type, at, mission.Point(entry.To), entry.Tag);
                continue;
            }
            for (int i = 0; i < entry.Count + entry.IfLeft * mission.Left; i++)
            {
                TilePoint spot = FindSpot(sim, type, at)
                    ?? throw new InvalidDataException($"{mission.Def.Id}: no room for {type.Id} at {entry.At}{def.Start}.");
                Building building = sim.SpawnBuilding(seat, type, spot.X, spot.Y, withFoundation: true);
                AddTag(sim.World.Scenario, entry.Tag, building.Id);
                if (type.GrantsUnitDef is not null)
                {
                    Spawn(sim, seat, type.GrantsUnitDef, spot);
                }
            }
        }
    }

    private static void PlaceLine(Simulation sim, Mission mission, int seat, BuildingDef type, TilePoint from, TilePoint to, string tag)
    {
        int steps = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
        for (int i = 0; i <= steps; i++)
        {
            int x = from.X + (to.X - from.X) * i / Math.Max(1, steps);
            int y = from.Y + (to.Y - from.Y) * i / Math.Max(1, steps);
            if (IsFree(sim.World, x, y, 1, 1, gap: 0))
            {
                AddTag(sim.World.Scenario, tag, sim.SpawnBuilding(seat, type, x, y, withFoundation: true).Id);
            }
        }
    }

    /// <summary>The closest free rock, in square rings around the place. Leaves a lane around everything but turrets and walls.</summary>
    private static TilePoint? FindSpot(Simulation sim, BuildingDef type, TilePoint center)
    {
        int left = center.X - type.Width / 2, top = center.Y - type.Height / 2;
        int gap = type.Role is BuildingRole.Turret or BuildingRole.Wall ? 0 : 1;
        for (int radius = 0; radius <= MaxPlacementRadius; radius++)
        {
            TilePoint? best = null;
            int bestDistance = int.MaxValue;
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int distance = dx * dx + dy * dy;
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == radius && distance < bestDistance
                        && IsFree(sim.World, left + dx, top + dy, type.Width, type.Height, gap))
                    {
                        best = new TilePoint(left + dx, top + dy);
                        bestDistance = distance;
                    }
                }
            }
            if (best is not null)
            {
                return best;
            }
        }
        return null;
    }

    private static bool IsFree(World world, int left, int top, int width, int height, int gap)
    {
        for (int y = top - gap; y < top + height + gap; y++)
        {
            for (int x = left - gap; x < left + width + gap; x++)
            {
                bool inside = x >= left && y >= top && x < left + width && y < top + height;
                if (!world.InBounds(x, y))
                {
                    if (inside)
                    {
                        return false;
                    }
                    continue;
                }
                int cell = world.CellOf(x, y);
                if (world.BuildingAt[cell] != 0 || (inside && world.Terrain[cell] != Terrain.Rock))
                {
                    return false;
                }
            }
        }
        return true;
    }

    internal static void SpawnUnits(Simulation sim, Mission mission, int seat, MissionUnits units)
    {
        MissionSeat def = mission.Def.Seats[seat];
        TilePoint at = mission.Point(units.At.Length > 0 ? units.At : def.Start);
        UnitDef type = sim.Data.Unit(units.Unit);
        int count = units.Count + units.IfLeft * mission.Left;
        if (units.By is not null)
        {
            Land(sim, mission, seat, units, type, count, at);
            return;
        }
        TilePoint to = units.To.Length > 0 ? mission.Point(units.To) : at;
        var ids = new List<int>();
        for (int i = 0; i < count; i++)
        {
            int steps = Math.Max(1, count - 1);
            var place = new TilePoint(at.X + (to.X - at.X) * i / steps, at.Y + (to.Y - at.Y) * i / steps);
            // Without room the unit is left out. A tag may then count fewer, but the match goes on.
            if (Spawn(sim, seat, type, place) is Unit unit)
            {
                ids.Add(unit.Id);
                AddTag(sim.World.Scenario, units.Tag, unit.Id);
            }
        }
        if (units.Attack.Length > 0)
        {
            AttackMove(sim, seat, ids, mission.Point(units.Attack));
        }
    }

    private static void Land(Simulation sim, Mission mission, int seat, MissionUnits units, UnitDef type, int count, TilePoint at)
    {
        MissionAircraft by = units.By!;
        Unit lift = sim.Airlift.SendLanding(
            seat, sim.Data.Unit(by.Unit), Cell(by.From), sim.World.CellOf(at.X, at.Y), Cell(by.Leave.Length > 0 ? by.Leave : by.From));
        AddTag(sim.World.Scenario, by.Tag, lift.Id);
        for (int i = 0; i < count; i++)
        {
            AddTag(sim.World.Scenario, units.Tag, sim.Airlift.Board(lift, type, units.Attack.Length > 0 ? Cell(units.Attack) : -1).Id);
        }

        int Cell(string point)
        {
            TilePoint place = mission.Point(point);
            return sim.World.CellOf(place.X, place.Y);
        }
    }

    /// <summary>Adds a unit near a place, or returns null when it is full there. Harvesters go to work at once.</summary>
    internal static Unit? Spawn(Simulation sim, int seat, UnitDef type, TilePoint at)
    {
        Unit? unit = sim.SpawnUnit(seat, type, sim.World.CellOf(at.X, at.Y), SpawnRadius);
        if (unit is not null && type.IsHarvester)
        {
            sim.Economy.StartHarvesting(unit, unit.Cell);
        }
        return unit;
    }

    internal static void AttackMove(Simulation sim, int seat, List<int> ids, TilePoint to)
    {
        if (ids.Count > 0)
        {
            sim.Commands.Execute(GameCommand.Units(CommandType.AttackMove, seat, ids, to.X, to.Y));
        }
    }

    private static void AddTag(ScenarioState state, string tag, int id)
    {
        if (tag.Length == 0)
        {
            return;
        }
        TagState? found = state.Tags.Find(item => item.Tag == tag);
        if (found is null)
        {
            found = new TagState { Tag = tag };
            state.Tags.Add(found);
        }
        found.Ids.Add(id);
    }

    /// <summary>One counter for every kind of loss that the mission asks about.</summary>
    private static void AddCounters(Simulation sim, Mission mission)
    {
        foreach (MissionObjective objective in mission.Def.Objectives)
        {
            if (objective.Unit.Length > 0)
            {
                Add(objective.Seat, isBuilding: false, sim.Data.Unit(objective.Unit).Index);
            }
        }
        foreach (MissionCondition when in mission.Def.Triggers.Select(trigger => trigger.When).Where(when => when.Type == ConditionType.Lost))
        {
            if (when.Unit.Length > 0)
            {
                Add(when.Seat, isBuilding: false, sim.Data.Unit(when.Unit).Index);
            }
            else if (when.Building.Length > 0)
            {
                Add(when.Seat, isBuilding: true, sim.Data.Building(when.Building).Index);
            }
        }

        void Add(int seat, bool isBuilding, int typeIndex)
        {
            List<LossCounter> losses = sim.World.Scenario.Losses;
            if (!losses.Any(item => item.Seat == seat && item.IsBuilding == isBuilding && item.TypeIndex == typeIndex))
            {
                losses.Add(new LossCounter { Seat = seat, IsBuilding = isBuilding, TypeIndex = typeIndex });
            }
        }
    }
}
