using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

public class CombatTests
{
    private static MatchSettings Factions(int first, int second)
    {
        MatchSettings settings = TestWorld.Settings();
        settings.Seats[0].Faction = first;
        settings.Seats[1].Faction = second;
        return settings;
    }

    private static Simulation Arena(int first = 0, int second = 0) => TestActions.Empty(settings: Factions(first, second));

    [Fact]
    public void DamageFollowsTheArmorTable()
    {
        Simulation sim = Arena();
        WeaponDef rifle = sim.Data.Weapon("rifle");
        Unit shooter = sim.Unit(0, "trooper", 10, 10);
        Unit tank = sim.Unit(1, "battle_tank", 12, 10);
        int before = tank.Health;
        sim.RunUntil(() => tank.Health < before, 60);
        Assert.Equal(Math.Max(1, rifle.Damage * rifle.DamageVsPercent.Heavy / 100), before - tank.Health);
        Assert.False(shooter.IsDead);
    }

    [Fact]
    public void RocketsBeatTanksAndRiflesBeatRockets()
    {
        Simulation sim = Arena();
        Unit tank = sim.Unit(1, "battle_tank", 14, 10);
        for (int i = 0; i < 6; i++)
        {
            sim.Unit(0, "rocket_trooper", 10, 9 + i % 3);
        }
        sim.RunUntil(() => tank.IsDead, 600);

        sim = Arena();
        Unit rocket = sim.Unit(1, "rocket_trooper", 13, 10);
        Unit trooper = sim.Unit(0, "trooper", 10, 10);
        sim.RunUntil(() => rocket.IsDead, 600);
        Assert.False(trooper.IsDead);
    }

    [Fact]
    public void UnitsOnlyFireAtWhatTheySee()
    {
        Simulation sim = Arena();
        Unit siege = sim.Unit(0, "siege_vehicle", 10, 10);
        Unit enemy = sim.Unit(1, "harvester", 18, 10);
        sim.Run(200);
        Assert.Equal(enemy.MaxHealth, enemy.Health);
        Assert.False(sim.Order(CommandType.Attack, siege, target: enemy.Id));
        sim.Unit(0, "scout", 10, 12);
        sim.Run(200);
        Assert.True(enemy.Health < enemy.MaxHealth);
    }

    [Fact]
    public void FogHidesWhatNobodyWatches()
    {
        Simulation sim = Arena();
        Unit scout = sim.Unit(0, "scout", 10, 10);
        Unit enemy = sim.Unit(1, "engineer", 14, 10);
        sim.Run(5);
        Assert.True(sim.View(0).CanSee(enemy));
        sim.Order(CommandType.Move, scout, 40, 40);
        sim.Run(400);
        int cell = sim.World.CellOf(14, 10);
        Assert.False(sim.View(0).CanSee(enemy));
        Assert.True(sim.View(0).IsExplored(cell));
        Assert.False(sim.View(0).IsVisible(cell));
        Assert.False(sim.View(1).IsExplored(sim.World.CellOf(8, 40)));
    }

    [Fact]
    public void AlliesShareSightAndDoNotFight()
    {
        MatchSettings settings = TestWorld.Settings(3);
        settings.Seats[1].Team = 0;
        Simulation sim = TestActions.Empty(settings: settings);
        Unit a = sim.Unit(0, "battle_tank", 10, 10), b = sim.Unit(1, "battle_tank", 12, 10);
        sim.Unit(1, "scout", 30, 30);
        sim.Run(100);
        Assert.Equal(a.MaxHealth, a.Health);
        Assert.Equal(b.MaxHealth, b.Health);
        Assert.True(sim.View(0).IsVisible(sim.World.CellOf(30, 30)));
        Assert.False(sim.View(2).IsVisible(sim.World.CellOf(30, 30)));
    }

    [Fact]
    public void AttackMoveFightsOnTheWayAndContinues()
    {
        Simulation sim = Arena();
        Unit tank = sim.Unit(0, "battle_tank", 8, 20);
        Unit enemy = sim.Unit(1, "trooper", 20, 21);
        sim.Order(CommandType.AttackMove, tank, 35, 20);
        sim.RunUntil(() => tank.Order == UnitOrder.Idle, 1500);
        Assert.True(enemy.IsDead);
        Assert.Equal((35, 20), tank.Tile(sim));
    }

    [Fact]
    public void AttackOrderChasesTheTarget()
    {
        Simulation sim = Arena();
        Unit car = sim.Unit(0, "armored_car", 10, 10);
        Unit prey = sim.Unit(1, "engineer", 14, 10);
        sim.Run(1);
        Assert.True(sim.Order(CommandType.Attack, car, target: prey.Id));
        sim.Order(CommandType.Move, prey, 40, 10);
        sim.RunUntil(() => prey.IsDead, 600);
        sim.Step([]);
        sim.Step([]);
        Assert.Equal(UnitOrder.Idle, car.Order);
    }

    /// <summary>A siege vehicle shells a harvester that one soldier stands next to, out of the soldier's range.</summary>
    private static (Simulation Sim, Unit Soldier, Unit Siege) ShelledNeighbour()
    {
        Simulation sim = Arena();
        Unit victim = sim.Unit(0, "harvester", 12, 10);
        Unit soldier = sim.Unit(0, "trooper", 10, 10);
        Unit siege = sim.Unit(1, "siege_vehicle", 20, 10);
        sim.Unit(0, "scout", 12, 13).Cooldown = 100000;
        sim.Unit(1, "scout", 20, 13).Cooldown = 100000;
        victim.Health = victim.MaxHealth = 100000;
        return (sim, soldier, siege);
    }

    [Fact]
    public void IdleUnitsHelpANeighbourAndReturn()
    {
        (Simulation sim, Unit soldier, Unit siege) = ShelledNeighbour();
        soldier.Health = soldier.MaxHealth = 100000;
        sim.RunUntil(() => soldier.IsRetaliating, 300);
        sim.RunUntil(() => siege.Health < siege.MaxHealth, 600);
        sim.Combat.Kill(siege, 0);
        foreach (Unit enemy in sim.World.Units.Where(unit => unit.Owner == 1 && unit.Def.Id == "scout"))
        {
            sim.Combat.Kill(enemy, 0);
        }
        sim.RunUntil(() => soldier.Order == UnitOrder.Idle, 600);
        Assert.Equal((10, 10), soldier.Tile(sim));
    }

    [Fact]
    public void IdleUnitsDefendABuilding()
    {
        Simulation sim = Arena();
        Building barracks = sim.Building(0, "barracks", 12, 10);
        Unit near = sim.Unit(0, "trooper", 10, 10), far = sim.Unit(0, "trooper", 2, 20);
        Unit siege = sim.Unit(1, "siege_vehicle", 21, 10);
        sim.Unit(1, "scout", 20, 14).Cooldown = 100000;
        sim.Unit(0, "scout", 14, 14).Cooldown = 100000;
        sim.Run(5);
        Assert.True(sim.Order(CommandType.Attack, siege, target: barracks.Id));
        sim.RunUntil(() => near.IsRetaliating, 300);
        Assert.True(barracks.Health < barracks.MaxHealth);
        Assert.Equal(siege.Id, near.OrderTarget);
        Assert.Equal(UnitOrder.Idle, far.Order);
    }

    [Fact]
    public void AMoveOrderComesBeforeHelping()
    {
        (Simulation sim, Unit soldier, _) = ShelledNeighbour();
        sim.Order(CommandType.Move, soldier, 10, 35);
        sim.RunUntil(() => soldier.Order == UnitOrder.Idle, 1500);
        Assert.Equal((10, 35), soldier.Tile(sim));
        sim.Run(300);
        Assert.Equal((10, 35), soldier.Tile(sim));
    }

    [Fact]
    public void TurretsNeedPower()
    {
        Simulation sim = Arena();
        Building turret = sim.Building(0, "cannon_turret", 10, 10);
        Unit enemy = sim.Unit(1, "harvester", 13, 10);
        Assert.True(sim.World.Players[0].LowPower);
        sim.Run(200);
        Assert.Equal(enemy.MaxHealth, enemy.Health);
        sim.Building(0, "power_plant", 6, 6);
        sim.Run(200);
        Assert.True(enemy.Health < enemy.MaxHealth);
        Assert.NotEqual(0, turret.AttackTarget);
    }

    [Fact]
    public void OnlySomeWeaponsReachAircraft()
    {
        Simulation sim = Arena();
        Unit lift = sim.Unit(1, "skylift", 14, 10);
        sim.Unit(0, "battle_tank", 12, 10);
        sim.Run(200);
        Assert.Equal(lift.MaxHealth, lift.Health);
        sim.Unit(0, "rocket_truck", 9, 10);
        sim.RunUntil(() => lift.IsDead, 600);
    }

    [Fact]
    public void EngineerCapturesABuilding()
    {
        Simulation sim = Arena();
        Building barracks = sim.Building(1, "barracks", 16, 10);
        Unit engineer = sim.Unit(0, "engineer", 13, 10);
        sim.Run(5);
        Assert.True(sim.Order(CommandType.Capture, engineer, target: barracks.Id));
        sim.RunUntil(() => barracks.Owner == 0, 300);
        sim.Step([]);
        Assert.Null(sim.World.FindUnit(engineer.Id));
        Assert.Equal(1, sim.World.Players[0].BuildingCounts[barracks.TypeIndex]);
    }

    [Fact]
    public void GasTurnsUnitsForAWhile()
    {
        Simulation sim = Arena(1);
        sim.Unit(0, "turncoat_truck", 10, 10);
        Unit tank = sim.Unit(1, "battle_tank", 15, 10);
        tank.Cooldown = 10000;
        sim.RunUntil(() => tank.Owner == 0, 300);
        Assert.Equal(1, tank.TrueOwner);
        sim.World.Units.RemoveAll(u => u.Def.Id == "turncoat_truck");
        sim.RunUntil(() => tank.Owner == 1, sim.Data.Weapon("turncoat_gas").EffectTicks + 5);
    }

    [Fact]
    public void SoundWaveHitsEveryoneInLine()
    {
        Simulation sim = Arena();
        sim.Unit(0, "resonance_tank", 10, 10);
        Unit[] line = [.. Enumerable.Range(12, 3).Select(x => sim.Unit(1, "harvester", x, 10))];
        Unit aside = sim.Unit(1, "harvester", 13, 13);
        sim.RunUntil(() => line.All(u => u.Health < u.MaxHealth), 200);
        Assert.Equal(aside.MaxHealth, aside.Health);
    }

    [Fact]
    public void PalacePowers()
    {
        for (int faction = 0; faction < 3; faction++)
        {
            Simulation sim = Arena(faction);
            sim.Building(0, "palace", 10, 10);
            for (int i = 0; i < 3; i++)
            {
                sim.Building(0, "power_plant", 4 + 2 * i, 4);
            }
            Building target = sim.Building(1, "barracks", 35, 35);
            PalacePower power = sim.Data.Factions[faction].PalacePower;
            var fire = new GameCommand { Type = CommandType.FirePalace, Seat = 0, X = 35, Y = 35 };
            Assert.False(sim.Do(fire));
            sim.World.Players[0].PalaceCharge = power.ChargeTicks;
            Assert.True(sim.Do(fire));
            Assert.InRange(sim.World.Players[0].PalaceCharge, 0, 1);
            if (power.Type == PalacePowerType.SummonUnits)
            {
                Assert.Equal(power.Count, sim.World.Units.Count(u => u.Def == power.UnitDef));
            }
            else
            {
                Assert.Single(sim.World.Projectiles);
                sim.RunUntil(() => sim.World.Projectiles.Count == 0, 400);
                Assert.InRange(target.Health, int.MinValue, target.MaxHealth);
            }
        }
    }

    [Fact]
    public void ShadeIsHiddenUntilCloseAndBlowsUpABuilding()
    {
        Simulation sim = Arena(1);
        Building barracks = sim.Building(1, "barracks", 20, 10);
        Unit guard = sim.Unit(1, "engineer", 28, 11);
        Unit shade = sim.Unit(0, "shade", 14, 10);
        sim.Run(5);
        Assert.False(sim.View(1).CanSee(shade));
        sim.Order(CommandType.Attack, shade, target: barracks.Id);
        sim.RunUntil(() => shade.IsDead, 300);
        Assert.True(barracks.Health < barracks.MaxHealth);
        Assert.False(guard.IsDead);
    }

    [Fact]
    public void PlayerWithoutBaseIsOutAndTheLastTeamWins()
    {
        Simulation sim = Arena();
        sim.Building(0, "barracks", 10, 10);
        foreach (Unit crawler in sim.World.Units)
        {
            sim.Combat.Kill(crawler, -1);
        }
        Building last = sim.Building(1, "barracks", 30, 30);
        Unit leftover = sim.Unit(1, "scout", 40, 40);
        sim.Combat.Destroy(last, 0);
        sim.Run(15);
        Assert.True(sim.World.Players[1].Eliminated);
        Assert.Null(sim.World.FindUnit(leftover.Id));
        Assert.True(sim.World.Finished);
        Assert.Equal(sim.World.Players[0].Team, sim.World.WinningTeam);
    }

    [Fact]
    public void CrawlerKeepsAPlayerAlive()
    {
        Simulation sim = Arena();
        sim.Run(40);
        Assert.False(sim.World.Finished);
    }
}
