using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Scenario;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>Elimination, victory and the statistics timeline.</summary>
internal sealed class RulesSystem(Simulation sim)
{
    private const int CheckInterval = 10;
    private const int SampleInterval = 30 * WorldMath.TicksPerSecond;

    /// <summary>A mission has its own rules for victory and defeat.</summary>
    private readonly ScenarioSystem? _scenario = sim.Mission is null ? null : new ScenarioSystem(sim, sim.Mission);

    private World World => sim.World;

    public void Update()
    {
        if (World.Tick % SampleInterval == 0)
        {
            Sample();
        }
        if (_scenario is not null)
        {
            _scenario.Update();
            return;
        }
        if (World.Tick % CheckInterval != 0)
        {
            return;
        }
        foreach (Player player in World.Players)
        {
            if (player.IsAlive && !HasBase(player.Seat))
            {
                Eliminate(player);
            }
        }
        CheckVictory();
    }

    private bool HasBase(int seat)
    {
        foreach (Building building in World.Buildings)
        {
            if (building.Owner == seat && building.Def.CountsForSurvival && !building.IsDead)
            {
                return true;
            }
        }
        foreach (Unit unit in World.Units)
        {
            if (unit.TrueOwner == seat && unit.Def.DeployDef is not null && !unit.IsDead)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Removes everything the player still owns. The player can stay and watch.</summary>
    public void Eliminate(Player player)
    {
        player.Eliminated = true;
        foreach (Unit unit in World.Units)
        {
            if (unit.TrueOwner == player.Seat && !unit.IsDead)
            {
                sim.Combat.Kill(unit, -1);
            }
        }
        foreach (Building building in World.Buildings)
        {
            if (building.Owner == player.Seat && !building.IsDead)
            {
                sim.Combat.Destroy(building, -1);
            }
        }
        sim.Raise(SimEventType.PlayerEliminated, player.Seat);
    }

    private void CheckVictory()
    {
        int firstTeam = -1, aliveTeam = -1;
        bool hadSeveralTeams = false, severalAlive = false, anyAlive = false;
        foreach (Player player in World.Players)
        {
            if (!player.IsActive)
            {
                continue;
            }
            hadSeveralTeams |= firstTeam >= 0 && player.Team != firstTeam;
            firstTeam = player.Team;
            if (player.Eliminated)
            {
                continue;
            }
            severalAlive |= anyAlive && player.Team != aliveTeam;
            aliveTeam = player.Team;
            anyAlive = true;
        }
        if ((hadSeveralTeams && !severalAlive) || !anyAlive)
        {
            Finish(anyAlive ? aliveTeam : -1);
        }
    }

    public void Finish(int winningTeam)
    {
        if (World.Finished)
        {
            return;
        }
        Sample();
        World.Finished = true;
        World.WinningTeam = winningTeam;
        sim.Raise(SimEventType.MatchFinished, -1, winningTeam);
    }

    private void Sample()
    {
        foreach (Player player in World.Players)
        {
            if (!player.IsActive)
            {
                continue;
            }
            int unitValue = 0, buildings = 0;
            foreach (Unit unit in World.Units)
            {
                unitValue += unit.TrueOwner == player.Seat ? unit.Def.Cost : 0;
            }
            foreach (Building building in World.Buildings)
            {
                buildings += building.Owner == player.Seat && building.Def.CountsForSurvival ? 1 : 0;
            }
            player.Stats.Timeline.Add(new StatSample
            {
                Tick = World.Tick, Credits = player.Credits, Harvested = player.Stats.CreditsHarvested,
                UnitValue = unitValue, BuildingCount = buildings,
            });
        }
    }
}
