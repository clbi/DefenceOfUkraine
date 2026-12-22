using System.Globalization;
using System.Text.Json;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Simulation.Scenario;

/// <summary>
/// An area on the campaign map, with the battlefield fought over there. On the planet map of Sandbreaker
/// the column and row are a cell. In Defence of Ukraine they are a place on the picture of the country,
/// in thousandths of its width and height.
/// </summary>
public sealed record CampaignRegion
{
    public required string Id { get; init; }
    public required int Column { get; init; }
    public required int Row { get; init; }

    /// <summary>Map id in the maps/campaign folder of the game, or empty for land that is never fought over.</summary>
    public required string Map { get; init; }

    /// <summary>Named tiles that missions refer to.</summary>
    public required IReadOnlyDictionary<string, TilePoint> Points { get; init; }

    public TilePoint Point(string name) => Points.TryGetValue(name, out TilePoint point)
        ? point
        : throw new InvalidDataException($"Region '{Id}' has no point '{name}'.");

    public bool Touches(CampaignRegion other) =>
        this != other && Math.Abs(Column - other.Column) <= 1 && Math.Abs(Row - other.Row) <= 1;
}

/// <summary>Everything in the campaign folder of a game. Loaded once and never changed.</summary>
public sealed class CampaignData
{
    public const int StepCount = 9;

    private sealed record CampaignFile
    {
        public required int SchemaVersion { get; init; }
        /// <summary>Those with a campaign of their own. The others are only enemies.</summary>
        public required IReadOnlyList<string> Factions { get; init; }
        /// <summary>Number of missions in each group.</summary>
        public required IReadOnlyList<int> Groups { get; init; }
        /// <summary>The groups before the missions were rearranged, so that campaigns saved then can go on.</summary>
        public IReadOnlyList<int> FormerGroups { get; init; } = [];
        public required IReadOnlyDictionary<string, string> Homes { get; init; }
        public required IReadOnlyDictionary<string, IReadOnlyList<string>> Bases { get; init; }
        public required IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<string>>> Technology { get; init; }
    }

    private sealed record RegionFile(int SchemaVersion, List<CampaignRegion> Regions);
    private sealed record MissionFile(int SchemaVersion, List<MissionDef> Missions);

    private readonly CampaignFile _file;
    private readonly Dictionary<string, List<MissionDef>> _missions = [];

    public IReadOnlyList<string> Factions => _file.Factions;
    public IReadOnlyList<CampaignRegion> Regions { get; }
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Bases => _file.Bases;
    public IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<string>>> Technology => _file.Technology;

    /// <param name="readFile">Returns the text of a file in the campaign folder.</param>
    public CampaignData(Func<string, string> readFile)
    {
        _file = Parse<CampaignFile>("campaign.json");
        Regions = Parse<RegionFile>("regions.json").Regions;
        if (_file.Groups.Sum() != StepCount || (_file.FormerGroups.Count > 0 && _file.FormerGroups.Sum() != StepCount))
        {
            throw new InvalidDataException("campaign.json: the groups must add up to nine missions.");
        }
        foreach (string faction in Factions)
        {
            List<MissionDef> missions = Parse<MissionFile>($"{faction}.json").Missions;
            if (missions.Count != StepCount || _file.Technology[faction].Count != StepCount)
            {
                throw new InvalidDataException($"{faction}: expected nine missions and nine technology steps.");
            }
            _missions[faction] = missions;
        }

        T Parse<T>(string name)
        {
            try
            {
                return JsonSerializer.Deserialize<T>(readFile(name), GameData.JsonOptions)
                    ?? throw new InvalidDataException($"{name} is empty.");
            }
            catch (JsonException error)
            {
                throw new InvalidDataException($"{name}: {error.Message}", error);
            }
        }
    }

    public static CampaignData LoadFromDirectory(string directory) =>
        new(name => File.ReadAllText(Path.Combine(directory, name)));

    public CampaignRegion Region(string id) => Regions.FirstOrDefault(region => region.Id == id)
        ?? throw new InvalidDataException($"Unknown region '{id}'.");

    /// <summary>The region a faction holds before its first mission.</summary>
    public CampaignRegion Home(string faction) => Region(_file.Homes[faction]);

    public MissionDef MissionDef(string faction, int number) => _missions[faction][number - 1];

    public Mission Mission(string faction, int number, int step) =>
        new(this, MissionDef(faction, number), faction, number, step);

    /// <summary>Finds a mission again from <see cref="Scenario.Mission.Key"/>.</summary>
    public Mission Mission(string key)
    {
        string[] parts = key.Split('@');
        foreach (string faction in Factions)
        {
            int number = _missions[faction].FindIndex(mission => mission.Id == parts[0]) + 1;
            if (number > 0 && parts.Length == 2
                && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int step)
                && step >= FirstStep(number) && step <= LastStep(number))
            {
                return Mission(faction, number, step);
            }
        }
        throw new InvalidDataException($"Unknown mission '{key}'.");
    }

    /// <summary>The first step at which a mission can be played, which is also the number of its group's first mission.</summary>
    public int FirstStep(int number) => FirstStep(number, _file.Groups);

    private static int FirstStep(int number, IReadOnlyList<int> groups)
    {
        int first = 1;
        foreach (int size in groups)
        {
            if (number < first + size)
            {
                return first;
            }
            first += size;
        }
        throw new ArgumentOutOfRangeException(nameof(number));
    }

    /// <summary>
    /// The victories of a saved campaign in an order that is possible now. Those from before the missions
    /// were rearranged keep their number, and a mission that now comes earlier counts as won. Returns null when
    /// the order was never possible.
    /// </summary>
    public IReadOnlyList<int>? InOrder(IReadOnlyList<int> won)
    {
        if (IsPossible(won, _file.Groups))
        {
            return won;
        }
        if (_file.FormerGroups.Count == 0 || !IsPossible(won, _file.FormerGroups))
        {
            return null;
        }
        List<int> order = [];
        foreach (int number in won.OrderBy(FirstStep))
        {
            order.AddRange(Enumerable.Range(1, FirstStep(number) - 1).Except(order));
            order.Add(number);
        }
        return [.. order.Distinct()];
    }

    /// <summary>Every group is finished before the next one begins.</summary>
    private static bool IsPossible(IReadOnlyList<int> won, IReadOnlyList<int> groups) =>
        won.Count <= StepCount && won.All(number => number is >= 1 and <= StepCount) && won.Distinct().Count() == won.Count
        && won.Select((number, index) => FirstStep(number, groups) == FirstStep(index + 1, groups)).All(fits => fits);

    public int LastStep(int number)
    {
        int first = FirstStep(number), last = first;
        while (last < StepCount && FirstStep(last + 1) == first)
        {
            last++;
        }
        return last;
    }
}
