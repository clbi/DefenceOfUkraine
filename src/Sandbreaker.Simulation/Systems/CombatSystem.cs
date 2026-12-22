using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>Targeting, firing, projectiles and damage.</summary>
internal sealed class CombatSystem(Simulation sim)
{
    private const int ScanInterval = 8;
    private const int ChaseInterval = 15;
    private const int AimTolerance = 48;
    private const int TurretBuildingTurnRate = 40;
    private const int AlertInterval = 200;
    private const int MissileSpeed = 300;
    private const int RetaliationTiles = 12;
    private const int HelpReach = 6 * WorldMath.TileSize;
    private const int SplashEdgePercent = 30;

    private World World => sim.World;

    public void Update()
    {
        foreach (Unit unit in World.Units)
        {
            if (unit.IsDead || unit.IsCarried)
            {
                continue;
            }
            if (unit.ConvertedTicks > 0 && --unit.ConvertedTicks == 0)
            {
                ChangeSide(unit, unit.TrueOwner);
            }
            if (unit.Order == UnitOrder.Capture)
            {
                UpdateCapture(unit);
            }
            else if (unit.Def.WeaponDef is not null)
            {
                UpdateUnit(unit, unit.Def.WeaponDef);
            }
        }
        // Buildings never appear or vanish while turrets fire, so the list is safe to walk.
        foreach (Building building in World.Buildings)
        {
            if (building.Def.WeaponDef is not null && !building.IsDead && World.Players[building.Owner].IsActive)
            {
                UpdateTurret(building, building.Def.WeaponDef);
            }
        }
        UpdateProjectiles();
    }

    // ---- Targets

    private readonly record struct Target(Unit? Unit, Building? Building)
    {
        public bool Exists => Unit is { IsDead: false, IsCarried: false } || Building is { IsDead: false };
        public int Id => Unit?.Id ?? Building?.Id ?? 0;
        public int Owner => Unit?.Owner ?? Building!.Owner;
        public int X => Unit?.X ?? Building!.CenterX;
        public int Y => Unit?.Y ?? Building!.CenterY;
        public ArmorType Armor => Unit?.Armor ?? Building!.Def.Armor;
        public int DistanceFrom(int x, int y) =>
            Unit is not null ? WorldMath.Distance(x, y, Unit.X, Unit.Y) : Geometry.DistanceTo(Building!, x, y);
    }

    private Target Find(int id) => id == 0 ? default : new Target(World.FindUnit(id), World.FindBuilding(id));

    /// <summary>The unit is known to the player and the weapon can hurt it.</summary>
    private bool CanAttack(int seat, WeaponDef weapon, Target target)
    {
        if (!target.Exists)
        {
            return false;
        }
        bool inAir = target.Unit?.IsInAir ?? false;
        if (inAir ? !weapon.TargetsAir : !weapon.TargetsGround)
        {
            return false;
        }
        if (weapon.Effect == WeaponEffect.Convert)
        {
            return target.Unit is not null && sim.Vision.CanTarget(seat, target.Unit);
        }
        return weapon.DamageVsPercent.For(target.Armor) > 0
            && (target.Unit is null ? sim.View(seat).CanSee(target.Building!) : sim.Vision.CanTarget(seat, target.Unit));
    }

    private static bool InRange(WeaponDef weapon, int range, int distance) => distance <= range && distance >= weapon.MinRange;

    /// <summary>
    /// The best enemy in reach: near, dangerous, and one the weapon is good against. A drone also
    /// leaves out what other drones will take care of.
    /// </summary>
    private int FindTarget(int seat, int x, int y, WeaponDef weapon, int reach, Unit? drone = null)
    {
        int best = 0;
        long bestScore = long.MaxValue;
        foreach (Unit unit in World.Units)
        {
            if (Math.Abs(unit.X - x) > reach || Math.Abs(unit.Y - y) > reach || World.AreAllies(seat, unit.Owner)
                || !World.Players[unit.Owner].IsActive)
            {
                continue;
            }
            int distance = WorldMath.Distance(x, y, unit.X, unit.Y);
            if (distance > reach || distance < weapon.MinRange || !CanAttack(seat, weapon, new Target(unit, null))
                || (drone is not null && IsLeftToOthers(drone, new Target(unit, null))))
            {
                continue;
            }
            long score = distance + (unit.Def.WeaponDef is null ? 3 * WorldMath.TileSize : 0) + Unsuitability(weapon, unit.Def.Armor);
            if (score < bestScore)
            {
                bestScore = score;
                best = unit.Id;
            }
        }
        foreach (Building building in World.Buildings)
        {
            if (World.AreAllies(seat, building.Owner) || building.Def.Role == BuildingRole.Wall || !World.Players[building.Owner].IsActive)
            {
                continue;
            }
            int distance = Geometry.DistanceTo(building, x, y);
            if (distance > reach || distance < weapon.MinRange || !CanAttack(seat, weapon, new Target(null, building))
                || (drone is not null && IsLeftToOthers(drone, new Target(null, building))))
            {
                continue;
            }
            long score = distance + (building.Def.WeaponDef is null ? 6 * WorldMath.TileSize : 0) + Unsuitability(weapon, building.Def.Armor);
            if (score < bestScore)
            {
                bestScore = score;
                best = building.Id;
            }
        }
        return best;
    }

    private static int Unsuitability(WeaponDef weapon, ArmorType armor) =>
        weapon.Effect == WeaponEffect.Convert ? 0 : (100 - Math.Min(100, weapon.DamageVsPercent.For(armor))) * 40;

    // ---- Units

    private void UpdateUnit(Unit unit, WeaponDef weapon)
    {
        if (unit.Cooldown > 0)
        {
            unit.Cooldown--;
        }
        if (unit.Order == UnitOrder.Attack)
        {
            Target target = Find(unit.OrderTarget);
            if (!CanAttack(unit.Owner, weapon, target) || (target.Exists && target.Owner == unit.Owner))
            {
                EndAttack(unit);
                return;
            }
            unit.AttackTarget = target.Id;
            Engage(unit, weapon, target, chase: true);
            return;
        }

        if (unit.Def.IsDrone)
        {
            HuntAsDrone(unit, weapon);
            return;
        }

        int range = sim.Trenches.RangeOf(unit, weapon);
        Target current = Find(unit.AttackTarget);
        bool keep = CanAttack(unit.Owner, weapon, current) && !World.AreAllies(unit.Owner, current.Owner)
            && InRange(weapon, range, current.DistanceFrom(unit.X, unit.Y));
        if (!keep)
        {
            unit.AttackTarget = 0;
        }
        bool canScan = !weapon.SelfDestruct
            && unit.Order is UnitOrder.Idle or UnitOrder.AttackMove or UnitOrder.Move or UnitOrder.Repair
            && !weapon.SelfDestruct;
        if (canScan && (World.Tick + unit.Id) % ScanInterval == 0 && (!keep || current.Building is { Def.Weapon: null }))
        {
            int found = FindTarget(unit.Owner, unit.X, unit.Y, weapon, range);
            unit.AttackTarget = found != 0 ? found : unit.AttackTarget;
            current = Find(unit.AttackTarget);
        }
        if (unit.AttackTarget != 0)
        {
            bool movingOn = unit.Order is UnitOrder.Move or UnitOrder.Repair;
            if (!movingOn || unit.Def.TurretTurnRate > 0)
            {
                Engage(unit, weapon, current, chase: false, holdPosition: !movingOn);
            }
            return;
        }
        if (unit.Def.TurretTurnRate > 0)
        {
            unit.TurretFacing = WorldMath.TurnTowards(unit.TurretFacing, unit.Facing, unit.Def.TurretTurnRate);
        }
        if (unit.IsRetaliating && !Find(unit.OrderTarget).Exists)
        {
            MovementSystem.ReturnToGuard(unit);
        }
        if (unit.Order == UnitOrder.AttackMove && unit.GoalCell < 0)
        {
            if (unit.Cell == unit.OrderCell)
            {
                MovementSystem.Arrive(unit);
            }
            else
            {
                sim.Movement.SetGoal(unit, unit.OrderCell, unit.OrderFlow);
            }
        }
    }

    /// <summary>A drone goes after anything it sees, unless it has been told to move.</summary>
    private void HuntAsDrone(Unit unit, WeaponDef weapon)
    {
        if (unit.Order is not (UnitOrder.Idle or UnitOrder.AttackMove) || (World.Tick + unit.Id) % ScanInterval != 0)
        {
            return;
        }
        int found = FindTarget(unit.Owner, unit.X, unit.Y, weapon, unit.Def.SightTiles * WorldMath.TileSize, unit);
        if (found != 0)
        {
            unit.Order = UnitOrder.Attack;
            unit.OrderTarget = found;
        }
    }

    /// <summary>Enough other drones are already on their way to destroy the target.</summary>
    private bool IsLeftToOthers(Unit drone, Target target)
    {
        long left = target.Unit?.Health ?? target.Building!.Health;
        foreach (Unit other in World.Units)
        {
            if (other != drone && other.Owner == drone.Owner && other.Order == UnitOrder.Attack && other.OrderTarget == target.Id
                && other.Def.IsDrone && !other.IsDead)
            {
                left -= WorldMath.Percent(other.Def.WeaponDef!.Damage, other.Def.WeaponDef.DamageVsPercent.For(target.Armor));
            }
        }
        return left <= 0;
    }

    private static void EndAttack(Unit unit)
    {
        unit.Order = UnitOrder.Idle;
        unit.OrderTarget = 0;
        unit.AttackTarget = 0;
        unit.GuardCell = unit.Cell;
        MovementSystem.Halt(unit);
    }

    private void Engage(Unit unit, WeaponDef weapon, Target target, bool chase, bool holdPosition = true)
    {
        int distance = target.DistanceFrom(unit.X, unit.Y);
        if (!InRange(weapon, sim.Trenches.RangeOf(unit, weapon), distance))
        {
            if (chase && (unit.GoalCell < 0 || (World.Tick + unit.Id) % ChaseInterval == 0))
            {
                Chase(unit, weapon, target, distance);
            }
            return;
        }
        if (holdPosition && unit.GoalCell >= 0)
        {
            MovementSystem.Halt(unit);
        }
        int heading = WorldMath.AngleOf(target.X - unit.X, target.Y - unit.Y);
        int facing;
        if (unit.Def.TurretTurnRate > 0)
        {
            facing = unit.TurretFacing = WorldMath.TurnTowards(unit.TurretFacing, heading, unit.Def.TurretTurnRate);
        }
        else
        {
            if (unit.NextCell >= 0)
            {
                return;
            }
            facing = unit.Facing = WorldMath.TurnTowards(unit.Facing, heading, unit.Def.TurnRate);
            unit.TurretFacing = facing;
        }
        if (unit.Cooldown > 0 || Math.Abs(WorldMath.AngleDelta(facing, heading)) > AimTolerance)
        {
            return;
        }
        unit.Cooldown = weapon.CooldownTicks;
        int damagePercent = World.Players[unit.TrueOwner].Faction.DamagePercent;
        Fire(weapon, unit.Owner, unit.Id, unit.X, unit.Y, target, damagePercent);
        if (weapon.SelfDestruct)
        {
            Kill(unit, -1);
        }
    }

    private void Chase(Unit unit, WeaponDef weapon, Target target, int distance)
    {
        int targetCell = World.CellAtWorld(target.X, target.Y);
        if (distance < weapon.MinRange)
        {
            // Too close: back off to the far side of the minimum range.
            int away = WorldMath.AngleOf(unit.X - target.X, unit.Y - target.Y);
            int reach = weapon.MinRange + WorldMath.TileSize;
            targetCell = World.CellAtWorld(
                target.X + (int)((long)WorldMath.Cos(away) * reach / 1024), target.Y + (int)((long)WorldMath.Sin(away) * reach / 1024));
        }
        sim.Movement.SetGoal(unit, targetCell);
    }

    private void UpdateCapture(Unit unit)
    {
        Building? target = World.FindBuilding(unit.OrderTarget);
        if (target is null || target.IsDead || World.AreAllies(unit.Owner, target.Owner))
        {
            EndAttack(unit);
            return;
        }
        if (unit.NextCell < 0 && Geometry.TilesFrom(target, World.CellX(unit.Cell), World.CellY(unit.Cell)) <= 1)
        {
            sim.Production.Capture(target, unit.Owner);
            Simulation.Consume(unit);
            return;
        }
        if (unit.GoalCell < 0 && (World.Tick + unit.Id) % ChaseInterval == 0)
        {
            sim.Movement.SetGoal(unit, World.CellOf(target.TileX, target.TileY));
        }
    }

    // ---- Turrets

    private void UpdateTurret(Building building, WeaponDef weapon)
    {
        if (building.Cooldown > 0)
        {
            building.Cooldown--;
        }
        if (building.Def.NeedsPower && World.Players[building.Owner].LowPower)
        {
            return;
        }
        Target target = Find(building.AttackTarget);
        int x = building.CenterX, y = building.CenterY;
        if (!CanAttack(building.Owner, weapon, target) || World.AreAllies(building.Owner, target.Owner)
            || !InRange(weapon, weapon.Range, target.DistanceFrom(x, y)))
        {
            building.AttackTarget = 0;
            if ((World.Tick + building.Id) % ScanInterval != 0)
            {
                return;
            }
            building.AttackTarget = FindTarget(building.Owner, x, y, weapon, weapon.Range);
            target = Find(building.AttackTarget);
            if (!target.Exists)
            {
                return;
            }
        }
        int heading = WorldMath.AngleOf(target.X - x, target.Y - y);
        building.TurretFacing = WorldMath.TurnTowards(building.TurretFacing, heading, TurretBuildingTurnRate);
        if (building.Cooldown == 0 && Math.Abs(WorldMath.AngleDelta(building.TurretFacing, heading)) <= AimTolerance)
        {
            building.Cooldown = weapon.CooldownTicks;
            Fire(weapon, building.Owner, building.Id, x, y, target, 100);
        }
    }

    // ---- Shots

    private void Fire(WeaponDef weapon, int seat, int sourceId, int x, int y, Target target, int damagePercent)
    {
        int targetX = target.X, targetY = target.Y;
        int homingId = target.Id;
        if (weapon.Inaccuracy > 0)
        {
            (targetX, targetY) = Scatter(targetX, targetY, weapon.Inaccuracy);
            homingId = 0;
        }
        sim.Raise(SimEventType.WeaponFired, seat, sourceId, weapon.Index, x, y, targetX, targetY);
        if (weapon.Effect == WeaponEffect.SonicLine)
        {
            SonicBlast(weapon, seat, sourceId, x, y, targetX, targetY, damagePercent);
        }
        else if (weapon.ProjectileSpeed == 0)
        {
            Impact(weapon, seat, sourceId, homingId, targetX, targetY, damagePercent, hitsEveryone: false);
        }
        else
        {
            Launch(weapon, seat, sourceId, homingId, x, y, targetX, targetY, damagePercent);
        }
    }

    private void Launch(WeaponDef weapon, int seat, int sourceId, int targetId, int x, int y, int targetX, int targetY, int damagePercent) =>
        World.Projectiles.Add(new Projectile
        {
            Id = World.NextId++, WeaponIndex = weapon.Index, Owner = seat, SourceId = sourceId, TargetId = targetId,
            X = x, Y = y, PreviousX = x, PreviousY = y, TargetX = targetX, TargetY = targetY, DamagePercent = damagePercent,
        });

    public void LaunchMissile(int seat, Building palace, WeaponDef weapon, int tileX, int tileY)
    {
        (int x, int y) = Scatter(tileX * WorldMath.TileSize + WorldMath.HalfTile, tileY * WorldMath.TileSize + WorldMath.HalfTile, weapon.Inaccuracy);
        Launch(weapon, seat, 0, 0, palace.CenterX, palace.CenterY, x, y, 100);
        sim.Raise(SimEventType.MissileLaunched, seat, palace.Id, weapon.Index, palace.CenterX, palace.CenterY, x, y);
    }

    private (int X, int Y) Scatter(int x, int y, int radius)
    {
        int angle = World.Random.Next(WorldMath.FullTurn);
        int distance = World.Random.Next(radius + 1);
        x += WorldMath.Cos(angle) * distance / 1024;
        y += WorldMath.Sin(angle) * distance / 1024;
        return (Math.Clamp(x, 0, World.Width * WorldMath.TileSize - 1), Math.Clamp(y, 0, World.Height * WorldMath.TileSize - 1));
    }

    private void UpdateProjectiles()
    {
        foreach (Projectile shot in World.Projectiles)
        {
            WeaponDef weapon = sim.Data.Weapons[shot.WeaponIndex];
            shot.PreviousX = shot.X;
            shot.PreviousY = shot.Y;
            Target target = Find(shot.TargetId);
            if (target.Exists)
            {
                shot.TargetX = target.X;
                shot.TargetY = target.Y;
            }
            else
            {
                shot.TargetId = 0;
            }
            int distance = WorldMath.Distance(shot.X, shot.Y, shot.TargetX, shot.TargetY);
            int speed = weapon.ProjectileSpeed > 0 ? weapon.ProjectileSpeed : MissileSpeed;
            if (distance > speed)
            {
                shot.X += (int)((long)(shot.TargetX - shot.X) * speed / distance);
                shot.Y += (int)((long)(shot.TargetY - shot.Y) * speed / distance);
                continue;
            }
            (shot.X, shot.Y) = (shot.TargetX, shot.TargetY);
            // Palace missiles have no source unit and hurt friend and foe.
            Impact(weapon, shot.Owner, shot.SourceId, shot.TargetId, shot.X, shot.Y, shot.DamagePercent, hitsEveryone: shot.SourceId == 0);
            shot.WeaponIndex = -1;
        }
        World.Projectiles.RemoveAll(shot => shot.WeaponIndex < 0);
    }

    private void Impact(WeaponDef weapon, int seat, int sourceId, int targetId, int x, int y, int damagePercent, bool hitsEveryone)
    {
        sim.Raise(SimEventType.ProjectileHit, seat, targetId, weapon.Index, x, y);
        Target direct = Find(targetId);
        if (direct.Exists)
        {
            Hit(weapon, seat, sourceId, direct, damagePercent);
        }
        if (weapon.SplashRadius <= 0)
        {
            return;
        }
        foreach (Unit unit in World.Units)
        {
            if (unit.IsDead || unit.IsCarried || unit.Id == targetId || (unit.IsInAir && !weapon.TargetsAir)
                || (!hitsEveryone && World.AreAllies(seat, unit.Owner)))
            {
                continue;
            }
            Splash(new Target(unit, null));
        }
        foreach (Building building in World.Buildings)
        {
            if (!building.IsDead && building.Id != targetId && (hitsEveryone || !World.AreAllies(seat, building.Owner)))
            {
                Splash(new Target(null, building));
            }
        }

        void Splash(Target target)
        {
            int distance = target.DistanceFrom(x, y);
            if (distance <= weapon.SplashRadius)
            {
                int falloff = 100 - (100 - SplashEdgePercent) * distance / weapon.SplashRadius;
                Hit(weapon, seat, sourceId, target, WorldMath.Percent(damagePercent, falloff));
            }
        }
    }

    /// <summary>The sound wave hurts every enemy along its whole range, not only the target.</summary>
    private void SonicBlast(WeaponDef weapon, int seat, int sourceId, int x, int y, int targetX, int targetY, int damagePercent)
    {
        int angle = WorldMath.AngleOf(targetX - x, targetY - y);
        int cos = WorldMath.Cos(angle), sin = WorldMath.Sin(angle);
        int endX = x + (int)((long)cos * weapon.Range / 1024), endY = y + (int)((long)sin * weapon.Range / 1024);
        sim.Raise(SimEventType.SonicBlast, seat, sourceId, weapon.Index, x, y, endX, endY);
        foreach (Unit unit in World.Units)
        {
            if (!unit.IsDead && !unit.IsCarried && !unit.Def.IsAircraft && !World.AreAllies(seat, unit.Owner) && IsOnLine(unit.X, unit.Y, 0))
            {
                Hit(weapon, seat, sourceId, new Target(unit, null), damagePercent);
            }
        }
        foreach (Building building in World.Buildings)
        {
            int size = Math.Min(building.Def.Width, building.Def.Height) * WorldMath.HalfTile;
            if (!building.IsDead && !World.AreAllies(seat, building.Owner) && IsOnLine(building.CenterX, building.CenterY, size))
            {
                Hit(weapon, seat, sourceId, new Target(null, building), damagePercent);
            }
        }

        bool IsOnLine(int px, int py, int size)
        {
            long along = ((long)(px - x) * cos + (long)(py - y) * sin) / 1024;
            long across = Math.Abs((long)(py - y) * cos - (long)(px - x) * sin) / 1024;
            return along >= -size && along <= weapon.Range + size && across <= weapon.SplashRadius + size;
        }
    }

    // ---- Damage

    private void Hit(WeaponDef weapon, int seat, int sourceId, Target target, int damagePercent)
    {
        if (weapon.Effect == WeaponEffect.Convert)
        {
            if (target.Unit is { Def.IsAircraft: false } unit && !World.AreAllies(seat, unit.Owner))
            {
                ChangeSide(unit, seat);
                unit.ConvertedTicks = unit.Owner == unit.TrueOwner ? 0 : weapon.EffectTicks;
                sim.Raise(SimEventType.UnitConverted, seat, unit.Id, unit.TypeIndex, unit.X, unit.Y);
            }
            return;
        }
        int versus = weapon.DamageVsPercent.For(target.Armor);
        if (versus <= 0)
        {
            return;
        }
        if (target.Unit is not null)
        {
            damagePercent = WorldMath.Percent(damagePercent, sim.Trenches.DamagePercent(target.Unit, weapon));
        }
        int damage = Math.Max(1, (int)((long)weapon.Damage * versus * damagePercent / 10_000));
        if (target.Unit is not null)
        {
            DamageUnit(target.Unit, damage, seat, sourceId);
        }
        else
        {
            DamageBuilding(target.Building!, damage, seat, sourceId);
        }
    }

    private void ChangeSide(Unit unit, int seat)
    {
        sim.Economy.StopHarvesting(unit);
        unit.Owner = seat;
        unit.Order = UnitOrder.Idle;
        unit.OrderTarget = 0;
        unit.AttackTarget = 0;
        MovementSystem.Halt(unit);
        if (unit.ConvertedTicks == 0 && unit.Def.IsHarvester)
        {
            sim.Economy.StartHarvesting(unit, unit.Cell);
        }
    }

    private void DamageUnit(Unit unit, int damage, int seat, int sourceId)
    {
        if (unit.Health <= damage)
        {
            Kill(unit, seat);
            Retaliate(new Target(unit, null), sourceId);
            return;
        }
        unit.Health -= damage;
        Player owner = World.Players[unit.Owner];
        if (unit.Def.IsHarvester && World.Tick - owner.LastHarvesterAlert >= AlertInterval)
        {
            owner.LastHarvesterAlert = World.Tick;
            sim.Raise(SimEventType.HarvesterUnderAttack, unit.Owner, unit.Id, unit.TypeIndex, unit.X, unit.Y);
        }
        Retaliate(new Target(unit, null), sourceId);
    }

    /// <summary>
    /// Idle units go after whoever hits them, or a unit or building of the same player close by, from
    /// beyond their own range. Afterwards they return to where they stood. Nobody leaves a trench for it.
    /// </summary>
    private void Retaliate(Target victim, int sourceId)
    {
        Target source = Find(sourceId);
        if (!source.Exists || World.AreAllies(victim.Owner, source.Owner))
        {
            return;
        }
        foreach (Unit unit in World.Units)
        {
            if (unit.Owner == victim.Owner && CanRespond(unit, source) && victim.DistanceFrom(unit.X, unit.Y) <= HelpReach)
            {
                unit.Order = UnitOrder.AttackMove;
                unit.OrderFlow = -1;
                unit.OrderTarget = sourceId;
                unit.GuardCell = unit.Cell;
                sim.Movement.SetGoal(unit, World.CellAtWorld(source.X, source.Y));
                unit.OrderCell = unit.GoalCell;
            }
        }
    }

    private bool CanRespond(Unit unit, Target source)
    {
        if (unit.Order != UnitOrder.Idle || unit.AttackTarget != 0 || unit.GoalCell >= 0 || unit.IsDead || unit.IsCarried
            || unit.Def.WeaponDef is not { SelfDestruct: false } weapon || sim.Trenches.Shelters(unit))
        {
            return false;
        }
        int distance = source.DistanceFrom(unit.X, unit.Y);
        return distance >= weapon.MinRange && distance <= RetaliationTiles * WorldMath.TileSize && CanAttack(unit.Owner, weapon, source);
    }

    private void DamageBuilding(Building building, int damage, int seat, int sourceId)
    {
        Player owner = World.Players[building.Owner];
        if (World.Tick - owner.LastBaseAlert >= AlertInterval)
        {
            owner.LastBaseAlert = World.Tick;
            sim.Raise(SimEventType.BaseUnderAttack, building.Owner, building.Id, building.TypeIndex, building.CenterX, building.CenterY);
        }
        building.Health -= damage;
        if (building.IsDead)
        {
            Destroy(building, seat);
        }
        Retaliate(new Target(null, building), sourceId);
    }

    /// <summary>Kills a unit. Seat is the killer, or -1.</summary>
    public void Kill(Unit unit, int seat)
    {
        unit.Health = 0;
        World.Players[unit.TrueOwner].Stats.UnitsLost++;
        if (seat >= 0 && !World.AreAllies(seat, unit.TrueOwner))
        {
            World.Players[seat].Stats.UnitsKilled++;
        }
        sim.Raise(SimEventType.UnitDestroyed, unit.Owner, unit.Id, unit.TypeIndex, unit.X, unit.Y);
    }

    public void Destroy(Building building, int seat)
    {
        building.Health = 0;
        World.Players[building.Owner].Stats.BuildingsLost++;
        if (seat >= 0 && !World.AreAllies(seat, building.Owner))
        {
            World.Players[seat].Stats.BuildingsDestroyed++;
        }
        sim.Raise(SimEventType.BuildingDestroyed, building.Owner, building.Id, building.TypeIndex, building.CenterX, building.CenterY);
    }
}
