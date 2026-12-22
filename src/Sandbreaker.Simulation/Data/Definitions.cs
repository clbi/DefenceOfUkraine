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

/// <summary>A unit, building or weapon.</summary>
public abstract record Item : Definition
{
    /// <summary>
    /// The id in Sandbreaker whose part this item plays, or null when it plays its own. The computer
    /// opponent, the sounds and missing pictures go by it, so that a second game can have items of its own.
    /// </summary>
    public required string? StandsFor { get; init; }

    public string Kind => StandsFor ?? Id;
}

/// <summary>A unit or building, which may belong to some factions only.</summary>
public abstract record ProducedItem : Item
{
    /// <summary>Factions that may have it. Empty means all.</summary>
    public required IReadOnlyList<string> Factions { get; init; }

    public bool IsFor(FactionDef faction) => Factions.Count == 0 || Factions.Contains(faction.Id);
}

public sealed record UnitDef : ProducedItem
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
    public required bool CanCrush { get; init; }
    public required bool Crushable { get; init; }
    public required bool CanCapture { get; init; }
    public required string? DeploysInto { get; init; }
    public required int CargoCapacity { get; init; }
    public required bool CarriesHarvesters { get; init; }
    public required bool Cloaked { get; init; }
    public required bool SpaceportStock { get; init; }

    /// <summary>Tiles an aircraft rolls on the ground before it stops. 0 for those that land straight down.</summary>
    public int LandingRun { get; init; }

    public bool IsHarvester => CargoCapacity > 0;
    public bool IsInfantry => Category == UnitCategory.Infantry;
    public bool IsVehicle => Category == UnitCategory.Vehicle;
    public bool IsAircraft => Category == UnitCategory.Aircraft;

    /// <summary>Flies into its target. Finds one by itself, unlike a saboteur on the ground.</summary>
    public bool IsDrone => IsAircraft && WeaponDef is { SelfDestruct: true };

    // Resolved after loading.
    public WeaponDef? WeaponDef { get; internal set; }
    public BuildingDef? ProducerDef { get; internal set; }
    public BuildingDef? DeployDef { get; internal set; }
    public IReadOnlyList<BuildingDef> RequiresDefs { get; internal set; } = [];
}

public sealed record BuildingDef : ProducedItem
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

public sealed record WeaponDef : Item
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

public enum ReinforcementSender { Eu, Nato }

/// <summary>Units that arrive together.</summary>
public sealed record ReinforcementPackage
{
    public required ReinforcementSender From { get; init; }

    /// <summary>How often it is picked compared with the others.</summary>
    public required int Weight { get; init; }
    public required int NotBeforeTicks { get; init; }
    public required IReadOnlyList<UnitCount> Units { get; init; }
}

/// <summary>Free units that allies send to every player of a faction now and then.</summary>
public sealed record ReinforcementRules
{
    public required int FirstTicks { get; init; }
    public required int IntervalTicks { get; init; }

    /// <summary>How long before the arrival the player is told what is coming.</summary>
    public required int WarningTicks { get; init; }
    public required IReadOnlyList<ReinforcementPackage> Packages { get; init; }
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
    public required ReinforcementRules? Reinforcements { get; init; }
}
