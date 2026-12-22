using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.Scenario;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>Fills an empty world from the map and the lobby settings.</summary>
internal static class MatchSetup
{
    public static void Build(Simulation sim)
    {
        World world = sim.World;
        MapData map = sim.Map;
        CrystalRules crystal = sim.Data.Rules.Crystal;
        world.Width = map.Width;
        world.Height = map.Height;
        world.Random = new DeterministicRandom(sim.Settings.Seed);
        int cells = world.CellCount;
        world.Terrain = new Terrain[cells];
        world.Crystal = new int[cells];
        world.CrystalMax = new int[cells];
        world.Foundation = new byte[cells];
        world.Trench = new byte[cells];
        world.BuildingAt = new int[cells];
        for (int cell = 0; cell < cells; cell++)
        {
            Terrain terrain = map.TerrainAt(world.CellX(cell), world.CellY(cell));
            world.Terrain[cell] = terrain;
            world.CrystalMax[cell] = terrain switch
            {
                Terrain.Crystal => crystal.AmountPerTile,
                Terrain.RichCrystal => crystal.RichAmountPerTile,
                _ => 0,
            };
            world.Crystal[cell] = world.CrystalMax[cell];
        }

        world.Players = new Player[MatchSettings.SeatCount];
        for (int seat = 0; seat < MatchSettings.SeatCount; seat++)
        {
            SeatSettings settings = sim.Settings.Seats[seat];
            var player = new Player
            {
                Seat = seat,
                Controller = settings.Controller,
                Name = settings.Name,
                FactionIndex = settings.Faction,
                // Empty seats can own neutral buildings and are nobody's ally.
                Team = settings.Controller == Controller.Empty ? -1 - seat : settings.Team,
                Color = settings.Color,
                Cash = settings.Credits >= 0 ? settings.Credits : sim.Settings.StartingCredits,
                Vision = new byte[cells],
            };
            player.Bind(sim.Data);
            player.ReinforcementTick = player.Faction.Reinforcements?.FirstTicks ?? 0;
            foreach (BuildingDef def in sim.Data.Buildings)
            {
                if (def.Role == BuildingRole.FabricationHub || sim.Data.Units.Any(unit => unit.ProducerDef == def))
                {
                    player.Queues.Add(new ProductionQueue { ProducerIndex = def.Index });
                }
            }
            world.Players[seat] = player;
        }
        world.SpaceportPrices = new int[sim.Data.Units.Count];
        sim.Production.RollSpaceportPrices();
        sim.Movement.Rebuild();

        if (sim.Mission is not null)
        {
            ScenarioSetup.Build(sim, sim.Mission);
        }
        else
        {
            foreach (Player player in world.Players)
            {
                if (player.IsActive)
                {
                    PlaceStartUnits(sim, player, map.StartPositions[sim.Settings.Seats[player.Seat].StartPosition]);
                }
            }
        }
        if (sim.Settings.SandBeastEnabled && sim.Data.Rules.SandBeast is not null)
        {
            foreach (TilePoint spawn in map.MawSpawns)
            {
                int x = spawn.X * WorldMath.TileSize + WorldMath.HalfTile;
                int y = spawn.Y * WorldMath.TileSize + WorldMath.HalfTile;
                world.Beasts.Add(new SandBeast
                {
                    Id = world.NextId++, X = x, Y = y, PreviousX = x, PreviousY = y, GoalX = x, GoalY = y,
                });
            }
        }
    }

    private static void PlaceStartUnits(Simulation sim, Player player, TilePoint start)
    {
        foreach (UnitCount entry in sim.Data.Rules.Start.Units)
        {
            UnitDef def = sim.Data.Unit(entry.Unit);
            if (!def.IsFor(player.Faction))
            {
                continue;
            }
            for (int i = 0; i < entry.Count; i++)
            {
                sim.SpawnUnit(player.Seat, def, sim.World.CellOf(start.X, start.Y));
            }
        }
    }
}
