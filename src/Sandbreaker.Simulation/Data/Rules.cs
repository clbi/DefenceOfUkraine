namespace Sandbreaker.Simulation.Data;

public sealed record Rules
{
    public required int SchemaVersion { get; init; }
    public required EconomyRules Economy { get; init; }
    public required PowerRules Power { get; init; }
    public required FoundationRules Foundation { get; init; }
    public required ConstructionRules Construction { get; init; }
    public required SpaceportRules Spaceport { get; init; }
    public required CrystalRules Crystal { get; init; }
    /// <summary>Null in a game without the Maw.</summary>
    public required SandBeastRules? SandBeast { get; init; }
    public required TeamRules Teams { get; init; }
    public required TerrainSpeedRules TerrainSpeedPercent { get; init; }
    public required StartRules Start { get; init; }
}

public sealed record EconomyRules
{
    public required IReadOnlyList<int> StartingCreditOptions { get; init; }
    public required int DefaultStartingCredits { get; init; }
    public required int BaseStorage { get; init; }
    public required int CancelRefundPercent { get; init; }
    public required int SellRefundPercent { get; init; }
    public required int HarvestPerTick { get; init; }
    public required int UnloadPerTick { get; init; }
}

public sealed record PowerRules
{
    public required int LowPowerProductionPercent { get; init; }
}

public sealed record FoundationRules
{
    public required int DecayIntervalTicks { get; init; }
    public required int DecayPermille { get; init; }
    public required int MinHealthPercent { get; init; }
}

public sealed record ConstructionRules
{
    public required int BuildRadiusTiles { get; init; }
    public required int ExtraFactorySpeedPercent { get; init; }
    public required int QueueLimit { get; init; }
    public required int RepairPermillePerTick { get; init; }
    public required int RepairCostPercent { get; init; }
}

public sealed record SpaceportRules
{
    public required int MinPricePercent { get; init; }
    public required int MaxPricePercent { get; init; }
    public required int PriceChangeTicks { get; init; }
    public required int DeliveryTicks { get; init; }
}

public sealed record CrystalRules
{
    public required int AmountPerTile { get; init; }
    public required int RichAmountPerTile { get; init; }
    public required int RegrowIntervalTicks { get; init; }
    public required int RegrowAmount { get; init; }
}

public sealed record TeamRules
{
    /// <summary>
    /// Everyone with the same faction is in one team, and the start positions of a map are shared
    /// out between the factions in order.
    /// </summary>
    public required bool ByFaction { get; init; }
    public required int MaxSize { get; init; }
}

public sealed record SandBeastRules
{
    public required int Speed { get; init; }
    public required int DetectionRadiusTiles { get; init; }
    public required int KillRadiusTiles { get; init; }
    public required int WarningTicks { get; init; }
    public required int DigestTicks { get; init; }
    public required int VehicleWeight { get; init; }
    public required int HarvesterWeight { get; init; }
}

/// <summary>Speed on each terrain in percent. 0 means the terrain cannot be entered.</summary>
public sealed record TerrainSpeeds
{
    public required int Rock { get; init; }
    public required int Sand { get; init; }
    public required int Dunes { get; init; }
    public required int Mountain { get; init; }

    public int For(Terrain terrain) => terrain switch
    {
        Terrain.Rock or Terrain.Bridge => Rock,
        Terrain.Dunes => Dunes,
        Terrain.Mountain or Terrain.Forest or Terrain.Town => Mountain,
        Terrain.Water => 0,
        _ => Sand,
    };
}

public sealed record TerrainSpeedRules
{
    public required TerrainSpeeds Infantry { get; init; }
    public required TerrainSpeeds Vehicle { get; init; }
}

public sealed record UnitCount
{
    public required string Unit { get; init; }
    public required int Count { get; init; }
}

public sealed record StartRules
{
    public required IReadOnlyList<UnitCount> Units { get; init; }
}
