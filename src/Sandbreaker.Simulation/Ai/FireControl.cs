using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>
/// Lets units in a fight finish off one enemy at a time, as a good player does. Half as many enemies
/// fire back sooner that way than when everyone shoots at their own.
/// </summary>
internal sealed class FireControl(Situation situation, Orders orders)
{
    /// <summary>Changing target costs time, so the new one has to be this much quicker to destroy.</summary>
    private const int SwitchPercent = 60;

    private readonly List<Unit> _enemies = [.. situation.EnemyUnits.Where(enemy => enemy.Def.WeaponDef is not null && !enemy.IsCarried)];

    public void Run(IReadOnlyList<Unit> units)
    {
        if (_enemies.Count == 0)
        {
            return;
        }
        // Damage already promised to each enemy, so that nobody wastes shots on one that is as good as dead.
        var promised = new int[_enemies.Count];
        foreach (Unit unit in units)
        {
            WeaponDef weapon = unit.Def.WeaponDef!;
            int best = -1, bestShots = int.MaxValue, currentShots = int.MaxValue, current = -1;
            for (int i = 0; i < _enemies.Count; i++)
            {
                int damage = DamageTo(weapon, _enemies[i]);
                int left = _enemies[i].Health - promised[i];
                if (damage <= 0 || left <= 0 || !IsInRange(unit, weapon, _enemies[i]))
                {
                    continue;
                }
                int shots = (left + damage - 1) / damage;
                if (_enemies[i].Id == unit.AttackTarget)
                {
                    current = i;
                    currentShots = shots;
                }
                if (shots < bestShots)
                {
                    best = i;
                    bestShots = shots;
                }
            }
            if (best < 0)
            {
                continue;
            }
            if (current >= 0 && bestShots * 100L >= currentShots * (long)SwitchPercent)
            {
                best = current;
            }
            promised[best] += 2 * DamageTo(weapon, _enemies[best]);
            if (best != current)
            {
                orders.Send(CommandType.Attack, unit, target: _enemies[best].Id);
            }
        }
    }

    private static int DamageTo(WeaponDef weapon, Unit enemy) =>
        weapon.Effect == WeaponEffect.Convert || (enemy.Def.IsAircraft ? !weapon.TargetsAir : !weapon.TargetsGround)
            ? 0
            : WorldMath.Percent(weapon.Damage, weapon.DamageVsPercent.For(enemy.Def.Armor));

    private static bool IsInRange(Unit unit, WeaponDef weapon, Unit enemy)
    {
        int distance = WorldMath.Distance(unit.X, unit.Y, enemy.X, enemy.Y);
        return distance <= weapon.Range && distance >= weapon.MinRange;
    }
}
