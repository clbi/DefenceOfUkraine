using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>Free units that allies send to the bases of some factions.</summary>
internal sealed class ReinforcementSystem(Simulation sim)
{
    /// <summary>A whole package has to find room around one building.</summary>
    private const int ArrivalRadius = 12;

    private World World => sim.World;

    public void Update()
    {
        foreach (Player player in World.Players)
        {
            // The rules are part of the skirmish. A mission decides itself what arrives.
            if (!player.IsAlive || sim.Mission is not null || player.Faction.Reinforcements is not { } rules)
            {
                continue;
            }
            if (player.ReinforcementPackage < 0 && World.Tick >= player.ReinforcementTick - rules.WarningTicks)
            {
                player.ReinforcementPackage = Pick(rules);
                sim.Raise(SimEventType.ReinforcementsAnnounced, player.Seat, 0, player.ReinforcementPackage);
            }
            // Without a building the units wait until there is one.
            if (World.Tick >= player.ReinforcementTick && ArrivalPlace(player.Seat) is { } place)
            {
                Arrive(player, rules, place);
            }
        }
    }

    private int Pick(ReinforcementRules rules)
    {
        int total = 0;
        foreach (ReinforcementPackage package in rules.Packages)
        {
            total += package.NotBeforeTicks <= World.Tick ? package.Weight : 0;
        }
        int roll = World.Random.Next(total);
        for (int i = 0; i < rules.Packages.Count; i++)
        {
            if (rules.Packages[i].NotBeforeTicks > World.Tick)
            {
                continue;
            }
            roll -= rules.Packages[i].Weight;
            if (roll < 0)
            {
                return i;
            }
        }
        throw new InvalidOperationException("No package can be sent yet.");
    }

    private void Arrive(Player player, ReinforcementRules rules, Building place)
    {
        foreach (UnitCount entry in rules.Packages[player.ReinforcementPackage].Units)
        {
            UnitDef def = sim.Data.Unit(entry.Unit);
            for (int i = 0; i < entry.Count; i++)
            {
                // Units without room are lost, which takes a base that is packed all around.
                if (sim.Production.SpawnAt(player.Seat, def, place, ArrivalRadius) is not null)
                {
                    player.Stats.UnitsBuilt++;
                }
            }
        }
        sim.Raise(SimEventType.ReinforcementsArrived, player.Seat, place.Id, player.ReinforcementPackage, place.CenterX, place.CenterY);
        player.ReinforcementPackage = -1;
        player.ReinforcementTick = World.Tick + rules.IntervalTicks;
    }

    /// <summary>The fabrication hub, or else the oldest building.</summary>
    private Building? ArrivalPlace(int seat)
    {
        Building? first = null;
        foreach (Building building in World.Buildings)
        {
            if (building.Owner != seat || building.IsDead || !building.Def.CountsForSurvival)
            {
                continue;
            }
            if (building.Def.Role == BuildingRole.FabricationHub)
            {
                return building;
            }
            first ??= building;
        }
        return first;
    }
}
