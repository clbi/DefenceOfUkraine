using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>
/// What separates the three levels: pace, planning and care. Never resources, prices or sight,
/// which are the same as for a human.
/// </summary>
internal sealed record AiProfile
{
    /// <summary>Ticks between decisions.</summary>
    public required int ThinkInterval { get; init; }

    /// <summary>Kinds of buildings in the order they are wanted. A lost building is missing again and gets rebuilt.</summary>
    public required IReadOnlyList<string> BuildOrder { get; init; }

    /// <summary>Lays foundations first, so that buildings do not decay.</summary>
    public required bool LaysFoundations { get; init; }

    /// <summary>Has an engineer dig a trench in front of the base, in a game with trenches.</summary>
    public required bool DigsTrenches { get; init; }

    /// <summary>Repairs buildings below this health.</summary>
    public required int RepairBelowPercent { get; init; }
    public required int Harvesters { get; init; }

    /// <summary>Units waiting in each factory.</summary>
    public required int QueueLength { get; init; }

    /// <summary>
    /// Credits left untouched by soldiers and luxury. A cautious player who saves is slower, but survives
    /// the loss of a harvester.
    /// </summary>
    public required int Reserve { get; init; }

    /// <summary>Stops producing at this army value in credits.</summary>
    public required int MaxArmyValue { get; init; }

    public required int FirstWaveTick { get; init; }
    public required int WaveInterval { get; init; }
    /// <summary>Army value of the first attack, and how much each one adds.</summary>
    public required int WaveValue { get; init; }
    public required int WaveGrowth { get; init; }
    public required int MaxWaveValue { get; init; }
    /// <summary>Attacks with everything it has. Otherwise only with what the wave asks for.</summary>
    public required bool AttacksWithAll { get; init; }
    /// <summary>Goes home when less than this is left of the attack. 0 fights to the end.</summary>
    public required int RetreatPercent { get; init; }

    /// <summary>Fast vehicles sent after harvesters, and the pause between raids.</summary>
    public required int RaidSize { get; init; }
    public required int RaidInterval { get; init; }

    /// <summary>
    /// The habits of an experienced player: scouts all match, builds what beats the units it has
    /// seen, concentrates its fire, and avoids fights it would lose in the open.
    /// </summary>
    public required bool Experienced { get; init; }

    /// <summary>Buys from the spaceport at or below this price. 0 never buys.</summary>
    public required int SpaceportPricePercent { get; init; }

    /// <summary>
    /// From here on every level attacks with all it has and sends everyone new after them, so that even
    /// matches between equals come to an end.
    /// </summary>
    public const int LateGameTick = 34000;
    /// <summary>The army limit grows by its normal size once per this time in the late game.</summary>
    private const int LateGrowthTicks = 18000;

    public int ArmyLimitAt(int tick) =>
        (int)(MaxArmyValue + (long)MaxArmyValue * Math.Max(0, tick - LateGameTick) / LateGrowthTicks);

    /// <summary>
    /// Army value the attack after <paramref name="wavesSent"/> others waits for. It does not grow with
    /// the match: armies that wait for more sit at home for good.
    /// </summary>
    public int NeededFor(int wavesSent) => Math.Min(MaxWaveValue, WaveValue + WaveGrowth * wavesSent);

    public static AiProfile For(Controller controller) => controller switch
    {
        Controller.AiEasy => Easy,
        Controller.AiHard => Hard,
        _ => Normal,
    };

    private static readonly AiProfile Easy = new()
    {
        ThinkInterval = 60,
        BuildOrder =
        [
            "power_plant", "refinery", "barracks", "refinery", "light_factory", "cannon_turret", "radar", "heavy_factory",
            "cannon_turret", "research_center",
        ],
        DigsTrenches = false,
        LaysFoundations = false,
        RepairBelowPercent = 0,
        Harvesters = 2,
        QueueLength = 1,
        Reserve = 3000,
        MaxArmyValue = 7000,
        FirstWaveTick = 12000,
        WaveInterval = 4800,
        WaveValue = 800,
        WaveGrowth = 600,
        MaxWaveValue = 6000,
        AttacksWithAll = false,
        RetreatPercent = 0,
        RaidSize = 1,
        RaidInterval = 6000,
        Experienced = false,
        SpaceportPricePercent = 0,
    };

    private static readonly AiProfile Normal = new()
    {
        ThinkInterval = 40,
        BuildOrder =
        [
            "power_plant", "refinery", "barracks", "light_factory", "refinery", "cannon_turret", "heavy_factory", "radar",
            "cannon_turret", "repair_pad", "rocket_turret", "research_center", "cannon_turret", "palace", "refinery",
            "rocket_turret", "spaceport",
        ],
        DigsTrenches = true,
        LaysFoundations = true,
        RepairBelowPercent = 60,
        Harvesters = 3,
        QueueLength = 1,
        Reserve = 400,
        MaxArmyValue = 12000,
        FirstWaveTick = 8400,
        WaveInterval = 3600,
        WaveValue = 1500,
        WaveGrowth = 800,
        MaxWaveValue = 9000,
        AttacksWithAll = true,
        RetreatPercent = 25,
        RaidSize = 2,
        RaidInterval = 3600,
        Experienced = false,
        SpaceportPricePercent = 85,
    };

    private static readonly AiProfile Hard = new()
    {
        ThinkInterval = 10,
        BuildOrder =
        [
            "power_plant", "refinery", "barracks", "light_factory", "refinery", "cannon_turret", "heavy_factory", "radar",
            "cannon_turret", "refinery", "research_center", "rocket_turret", "heavy_factory", "repair_pad", "cannon_turret",
            "rocket_turret", "palace", "barracks", "cannon_turret", "refinery", "spaceport", "rocket_turret",
        ],
        DigsTrenches = true,
        LaysFoundations = true,
        RepairBelowPercent = 80,
        Harvesters = 7,
        QueueLength = 2,
        Reserve = 1000,
        MaxArmyValue = 25000,
        FirstWaveTick = 9000,
        WaveInterval = 2400,
        WaveValue = 4000,
        WaveGrowth = 1200,
        MaxWaveValue = 16000,
        AttacksWithAll = true,
        RetreatPercent = 35,
        RaidSize = 3,
        RaidInterval = 2400,
        Experienced = true,
        SpaceportPricePercent = 100,
    };
}
