using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Simulation.Scenario;

// These records mirror <faction>.json in the campaign folder of a game. Seat 0 is always the human player.
// Places are names of points in regions.json. Times are ticks. An IfLeft value is added once for
// each other mission in the same group that was won before this one.

/// <summary>Who runs a seat. Passive guards what it has, Neutral only owns buildings.</summary>
public enum MissionController { Human, Passive, Neutral, AiEasy, AiNormal, AiHard }

public enum ObjectiveType
{
    /// <summary>Have Amount credits at one moment.</summary>
    Bank,
    /// <summary>Unload Amount credits of Solite in total.</summary>
    Deliver,
    /// <summary>Seat has no buildings and no mobile construction units left.</summary>
    DestroyAll,
    /// <summary>Amount entities with the tag Target are gone, or Amount units of type Unit that belonged to Seat.</summary>
    Destroy,
    /// <summary>Own everything with the tag Target.</summary>
    Capture,
    /// <summary>Have Amount units in Zone, only those with the tag Target when it is set.</summary>
    Reach,
    /// <summary>Be alone in Zone for Amount ticks in total.</summary>
    Hold,
    /// <summary>Last until tick Amount.</summary>
    Survive,
    /// <summary>Win without losing a unit of type Unit. Only for optional objectives.</summary>
    NoLosses,
}

public enum FailureType
{
    /// <summary>Fewer than Amount entities with the tag Target are left.</summary>
    Lose,
    /// <summary>Tick Amount has come.</summary>
    Time,
    /// <summary>Seat has unloaded Amount credits.</summary>
    Rival,
}

public enum ConditionType
{
    /// <summary>Tick Amount has come.</summary>
    Time,
    /// <summary>Amount ticks remain of the time limit.</summary>
    TimeLeft,
    /// <summary>Amount of the listed Objectives are done.</summary>
    ObjectivesDone,
    /// <summary>The first of Objectives has made Amount progress.</summary>
    Progress,
    /// <summary>An enemy stands in the zone of the first of Objectives, after the player has held it.</summary>
    Contested,
    /// <summary>Amount of the player's units, or units tagged Target, are in Zone.</summary>
    ZoneEntered,
    /// <summary>The player sees something with the tag Target, or anything of Seat.</summary>
    Seen,
    BeastSeen,
    /// <summary>The Maw has eaten a unit of type Unit that belonged to Seat.</summary>
    BeastAte,
    /// <summary>Amount entities tagged Target are gone, or Amount units of type Unit or buildings of type Building of Seat.</summary>
    Lost,
    /// <summary>Something tagged Target is below Amount percent health.</summary>
    Damaged,
    /// <summary>One of Seat's units of type Unit has lost health.</summary>
    UnitHurt,
    StorageFull,
    LowPower,
    /// <summary>Seat has unloaded Amount credits.</summary>
    Delivered,
    /// <summary>The player owns a finished building of type Building.</summary>
    Owns,
    /// <summary>Amount enemies are eliminated, or Seat when it is set.</summary>
    Eliminated,
    /// <summary>Less than Amount percent of the crystal in Zone is left.</summary>
    FieldLow,
    /// <summary>The player has destroyed Amount units and buildings.</summary>
    Kills,
}

public sealed record MissionUnits
{
    public required string Unit { get; init; }
    public int Count { get; init; } = 1;
    public int IfLeft { get; init; }

    /// <summary>Where they appear. Empty means the start of their seat.</summary>
    public string At { get; init; } = "";

    /// <summary>When set, they stand in a line from At to here, which makes a column on a road.</summary>
    public string To { get; init; } = "";

    /// <summary>Attack towards this place. Empty means stay and guard.</summary>
    public string Attack { get; init; } = "";
    public string Tag { get; init; } = "";

    /// <summary>Come with this aircraft, which lands at At. They are lost if it is shot down first.</summary>
    public MissionAircraft? By { get; init; }
}

/// <summary>An aircraft that flies in, lands, lets everybody out and flies away.</summary>
public sealed record MissionAircraft
{
    public required string Unit { get; init; }
    public required string From { get; init; }

    /// <summary>Where it leaves the map. Empty means the way it came.</summary>
    public string Leave { get; init; } = "";
    public string Tag { get; init; } = "";
}

public sealed record MissionBuildings
{
    public required string Building { get; init; }
    public int Count { get; init; } = 1;
    public int IfLeft { get; init; }
    public string At { get; init; } = "";

    /// <summary>When set, the buildings form a line from At to here and Count is ignored.</summary>
    public string To { get; init; } = "";
    public string Tag { get; init; } = "";
}

public sealed record MissionSeat
{
    public required MissionController Controller { get; init; }
    public required string Faction { get; init; }
    public required int Team { get; init; }
    public string Start { get; init; } = "";
    public int Credits { get; init; }
    public int CreditsIfLeft { get; init; }

    /// <summary>Head start in the count of unloaded credits.</summary>
    public int DeliveredIfLeft { get; init; }

    /// <summary>Name of a building list in campaign.json, placed around Start.</summary>
    public string Base { get; init; } = "";
    public IReadOnlyList<MissionBuildings> Buildings { get; init; } = [];
    public IReadOnlyList<MissionUnits> Units { get; init; } = [];

    /// <summary>Gets a free harvester when it has a refinery but fewer harvesters than this.</summary>
    public int ReliefHarvesters { get; init; }

    /// <summary>The palace does not charge until a trigger unlocks it.</summary>
    public bool PalaceLocked { get; init; }

    /// <summary>Places this seat sees through the whole mission, as if somebody there called in what passes.</summary>
    public IReadOnlyList<MissionWatch> Watch { get; init; } = [];
}

public sealed record MissionWatch
{
    public required string At { get; init; }
    public required int Radius { get; init; }
}

public sealed record MissionZone
{
    public required string Id { get; init; }
    public required string At { get; init; }
    public required int Radius { get; init; }
}

public sealed record MissionObjective
{
    public required ObjectiveType Type { get; init; }
    public int Amount { get; init; } = 1;
    public int Seat { get; init; }
    public string Target { get; init; } = "";
    public string Unit { get; init; } = "";
    public string Zone { get; init; } = "";

    /// <summary>Objectives that must be done before this one counts.</summary>
    public IReadOnlyList<int> After { get; init; } = [];

    /// <summary>Extra starting credits in the next mission. Above 0 makes the objective optional.</summary>
    public int Bonus { get; init; }
    public bool IsOptional => Bonus > 0;
}

public sealed record MissionFailure
{
    public required FailureType Type { get; init; }
    public int Amount { get; init; } = 1;
    public int IfLeft { get; init; }
    public int Seat { get; init; }
    public string Target { get; init; } = "";

    /// <summary>Stops counting when this objective is done. -1 means never.</summary>
    public int Until { get; init; } = -1;
}

public sealed record MissionCondition
{
    public required ConditionType Type { get; init; }
    public int Amount { get; init; } = 1;
    public int Seat { get; init; } = -1;
    public string Target { get; init; } = "";
    public string Unit { get; init; } = "";
    public string Building { get; init; } = "";
    public string Zone { get; init; } = "";
    public IReadOnlyList<int> Objectives { get; init; } = [];
}

/// <summary>Fires once, on the first tick its condition holds.</summary>
public sealed record MissionTrigger
{
    public required MissionCondition When { get; init; }

    /// <summary>Show the event text with the number of this trigger, counted from 1.</summary>
    public bool Message { get; init; } = true;
    public IReadOnlyList<MissionSpawn> Spawn { get; init; } = [];

    /// <summary>All units of this seat attack towards AttackTo.</summary>
    public int AttackSeat { get; init; } = -1;
    public string AttackTo { get; init; } = "";

    /// <summary>The player explores the land around every building of this seat.</summary>
    public int RevealSeat { get; init; } = -1;
    public int UnlockPalaceSeat { get; init; } = -1;
}

public sealed record MissionSpawn
{
    public required int Seat { get; init; }
    public required MissionUnits Units { get; init; }
}

/// <summary>Attacks that keep coming.</summary>
public sealed record MissionWaves
{
    public required int Seat { get; init; }
    public required int First { get; init; }
    public required int Every { get; init; }
    public required int Size { get; init; }
    public required int Growth { get; init; }
    public required int MaxSize { get; init; }
    public int IfLeft { get; init; }

    /// <summary>Waves take turns between these places.</summary>
    public required IReadOnlyList<string> From { get; init; }
    public required string To { get; init; }

    /// <summary>Unit types, repeated until the wave is full.</summary>
    public required IReadOnlyList<string> Units { get; init; }

    /// <summary>The waves stop when this seat is eliminated.</summary>
    public bool NeedsBase { get; init; }
}

/// <summary>A mission as written in the campaign files.</summary>
public sealed record MissionDef
{
    public required string Id { get; init; }
    public required string Region { get; init; }
    public required bool Maw { get; init; }
    public required IReadOnlyList<MissionSeat> Seats { get; init; }
    public IReadOnlyList<MissionZone> Zones { get; init; } = [];
    public required IReadOnlyList<MissionObjective> Objectives { get; init; }
    public IReadOnlyList<MissionFailure> Failures { get; init; } = [];
    public IReadOnlyList<MissionTrigger> Triggers { get; init; } = [];
    public IReadOnlyList<MissionWaves> Waves { get; init; } = [];
}

/// <summary>A mission at a certain step of the campaign, ready to play. Never changes during a match.</summary>
public sealed class Mission(CampaignData campaign, MissionDef def, string faction, int number, int step)
{
    public MissionDef Def { get; } = def;
    public string Faction { get; } = faction;

    /// <summary>1 to 9, as in the mission id.</summary>
    public int Number { get; } = number;

    /// <summary>How many missions of the campaign this is, 1 to 9. Decides the technology.</summary>
    public int Step { get; } = step;

    /// <summary>Other missions in the group won before this one.</summary>
    public int Left { get; } = step - campaign.FirstStep(number);

    public CampaignRegion Region { get; } = campaign.Region(def.Region);

    /// <summary>Goes into <c>MatchSettings.MissionId</c>, so that saves and replays find the same mission.</summary>
    public string Key => $"{Def.Id}@{Step}";

    public string TextKey(string field) => $"campaign.{Def.Id}.{field}";

    public TilePoint Point(string name) => Region.Point(name);

    public MissionZone Zone(string id) => Def.Zones.First(zone => zone.Id == id);

    public IReadOnlyList<string> BaseBuildings(string name) => campaign.Bases[name];

    /// <summary>Ids of units and buildings that a faction may make at this step.</summary>
    public IEnumerable<string> Technology(string factionId) => campaign.Technology[factionId].Take(Step).SelectMany(ids => ids);
}
