namespace Sandbreaker.Simulation.Data;

// These records mirror game/data/balance/*.json. Integers only: 1024 distance units per tile,
// 20 ticks per second, 1024 angle units per turn, multipliers in percent.

public enum UnitCategory { Infantry, Vehicle, Aircraft }

public enum ArmorType { None, Light, Heavy, Building, Aircraft }

public enum BuildingRole
{
    FabricationHub, Foundation, Power, Refinery, Silo, Factory, Radar,
    RepairPad, Wall, Turret, Research, Spaceport, Palace,
}

public enum WeaponEffect { None, SonicLine, Convert }

public enum PalacePowerType { SummonUnits, Missile }

public abstract record Definition
{
    public required string Id { get; init; }

    /// <summary>Position in its file. State refers to definitions by this number.</summary>
    public int Index { get; internal set; }
}

public sealed record UnitDef : Definition
{
    public required UnitCategory Category { get; init; }
    public required ArmorType Armor { get; init; }
    public required int Cost { get; init; }
    public required int BuildTicks { get; init; }
    public required int Health { get; init; }
    public required int Speed { get; init; }
    public required int TurnRate { get; init; }
    public required int TurretTurnRate { get; init; }
    public required int SightTiles { get; init; }
    public required string? Weapon { get; init; }
    public required string? ProducedAt { get; init; }
    public required IReadOnlyList<string> Requires { get; init; }
    public required IReadOnlyList<string> Factions { get; init; }
    public required bool CanCrush { get; init; }
    public required bool Crushable { get; init; }
    public required bool CanCapture { get; init; }
    public required string? DeploysInto { get; init; }
    public required int CargoCapacity { get; init; }
    public required bool CarriesHarvesters { get; init; }
    public required bool Cloaked { get; init; }
    public required bool SpaceportStock { get; init; }

    public bool IsHarvester => CargoCapacity > 0;
    public bool IsInfantry => Category == UnitCategory.Infantry;
    public bool IsVehicle => Category == UnitCategory.Vehicle;
    public bool IsAircraft => Category == UnitCategory.Aircraft;

    // Resolved after loading.
    public WeaponDef? WeaponDef { get; internal set; }
    public BuildingDef? ProducerDef { get; internal set; }
    public BuildingDef? DeployDef { get; internal set; }
    public IReadOnlyList<BuildingDef> RequiresDefs { get; internal set; } = [];
}

public sealed record BuildingDef : Definition
{
    public required BuildingRole Role { get; init; }
    public required ArmorType Armor { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required int Cost { get; init; }
    public required int BuildTicks { get; init; }
    public required int Health { get; init; }
    public required int PowerProduced { get; init; }
    public required int PowerUsed { get; init; }
    public required bool NeedsPower { get; init; }
    public required int Storage { get; init; }
    public required int SightTiles { get; init; }
    public required string? Weapon { get; init; }
    public required IReadOnlyList<string> Requires { get; init; }
    public required bool NeedsFoundation { get; init; }
    public required string? GrantsUnit { get; init; }

    /// <summary>The fabrication hub only comes from deploying a mobile construction unit.</summary>
    public bool IsBuildable => Role != BuildingRole.FabricationHub;

    /// <summary>Walls do not keep a player alive and foundations never become entities.</summary>
    public bool CountsForSurvival => Role is not (BuildingRole.Wall or BuildingRole.Foundation);

    public WeaponDef? WeaponDef { get; internal set; }
    public UnitDef? GrantsUnitDef { get; internal set; }
    public IReadOnlyList<BuildingDef> RequiresDefs { get; internal set; } = [];
}

public sealed record DamageTable
{
    public required int None { get; init; }
    public required int Light { get; init; }
    public required int Heavy { get; init; }
    public required int Building { get; init; }
    public required int Aircraft { get; init; }

    public int For(ArmorType armor) => armor switch
    {
        ArmorType.None => None,
        ArmorType.Light => Light,
        ArmorType.Heavy => Heavy,
        ArmorType.Building => Building,
        _ => Aircraft,
    };
}

public sealed record WeaponDef : Definition
{
    public required int Damage { get; init; }
    public required int Range { get; init; }
    public required int MinRange { get; init; }
    public required int CooldownTicks { get; init; }

    /// <summary>World units per tick. 0 hits instantly.</summary>
    public required int ProjectileSpeed { get; init; }
    public required int SplashRadius { get; init; }
    public required int Inaccuracy { get; init; }
    public required bool TargetsGround { get; init; }
    public required bool TargetsAir { get; init; }
    public required DamageTable DamageVsPercent { get; init; }
    public required WeaponEffect Effect { get; init; }
    public required int EffectTicks { get; init; }
    public required bool SelfDestruct { get; init; }
}

public sealed record PalacePower
{
    public required PalacePowerType Type { get; init; }
    public required string? Unit { get; init; }
    public required int Count { get; init; }
    public required string? Weapon { get; init; }
    public required int ChargeTicks { get; init; }
    public UnitDef? UnitDef { get; internal set; }
    public WeaponDef? WeaponDef { get; internal set; }
}

public sealed record FactionDef : Definition
{
    public required int CostPercent { get; init; }
    public required int BuildTimePercent { get; init; }
    public required int HealthPercent { get; init; }
    public required int SpeedPercent { get; init; }
    public required int DamagePercent { get; init; }
    public required string SpecialUnit { get; init; }
    public required PalacePower PalacePower { get; init; }
}
