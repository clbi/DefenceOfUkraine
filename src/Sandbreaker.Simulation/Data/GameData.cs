using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sandbreaker.Simulation.Data;

/// <summary>All balance data, loaded once and never changed. Unknown or missing keys are errors.</summary>
public sealed class GameData
{
    public static readonly IReadOnlyList<string> FileNames =
        ["rules.json", "weapons.json", "units.json", "buildings.json", "factions.json"];

    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        IgnoreReadOnlyProperties = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public Rules Rules { get; }
    public IReadOnlyList<WeaponDef> Weapons { get; }
    public IReadOnlyList<UnitDef> Units { get; }
    public IReadOnlyList<BuildingDef> Buildings { get; }
    public IReadOnlyList<FactionDef> Factions { get; }

    /// <summary>Hash of all balance files. Players must have the same one to join a match.</summary>
    public string ContentHash { get; }

    private sealed record WeaponFile(int SchemaVersion, List<WeaponDef> Weapons);
    private sealed record UnitFile(int SchemaVersion, List<UnitDef> Units);
    private sealed record BuildingFile(int SchemaVersion, List<BuildingDef> Buildings);
    private sealed record FactionFile(int SchemaVersion, List<FactionDef> Factions);

    /// <param name="readFile">Returns the text of a file in game/data/balance.</param>
    public GameData(Func<string, string> readFile)
    {
        var texts = FileNames.ToDictionary(name => name, name => readFile(name).ReplaceLineEndings("\n"));
        ContentHash = HashText(string.Join('\0', FileNames.Select(name => texts[name])));

        Rules = Parse<Rules>("rules.json");
        Weapons = Number(Parse<WeaponFile>("weapons.json").Weapons);
        Units = Number(Parse<UnitFile>("units.json").Units);
        Buildings = Number(Parse<BuildingFile>("buildings.json").Buildings);
        Factions = Number(Parse<FactionFile>("factions.json").Factions);
        Resolve();

        T Parse<T>(string name)
        {
            try
            {
                return JsonSerializer.Deserialize<T>(texts[name], JsonOptions)
                    ?? throw new InvalidDataException($"{name} is empty.");
            }
            catch (JsonException error)
            {
                throw new InvalidDataException($"{name}: {error.Message}", error);
            }
        }
    }

    public static GameData LoadFromDirectory(string directory) =>
        new(name => File.ReadAllText(Path.Combine(directory, name)));

    public UnitDef Unit(string id) => Find(Units, id);
    public BuildingDef Building(string id) => Find(Buildings, id);
    public WeaponDef Weapon(string id) => Find(Weapons, id);
    public FactionDef Faction(string id) => Find(Factions, id);

    public static string HashText(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];

    private static T Find<T>(IReadOnlyList<T> list, string id) where T : Definition
    {
        foreach (T item in list)
        {
            if (item.Id == id)
            {
                return item;
            }
        }
        throw new InvalidDataException($"Unknown {typeof(T).Name} id '{id}'.");
    }

    private static List<T> Number<T>(List<T> items) where T : Definition
    {
        var seen = new HashSet<string>();
        for (int i = 0; i < items.Count; i++)
        {
            items[i].Index = i;
            if (!seen.Add(items[i].Id))
            {
                throw new InvalidDataException($"Duplicate id '{items[i].Id}'.");
            }
        }
        return items;
    }

    private void Resolve()
    {
        foreach (UnitDef unit in Units)
        {
            unit.WeaponDef = unit.Weapon is null ? null : Weapon(unit.Weapon);
            unit.ProducerDef = unit.ProducedAt is null ? null : Building(unit.ProducedAt);
            unit.DeployDef = unit.DeploysInto is null ? null : Building(unit.DeploysInto);
            unit.RequiresDefs = unit.Requires.Select(Building).ToArray();
            CheckFactions(unit);
        }
        foreach (BuildingDef building in Buildings)
        {
            building.WeaponDef = building.Weapon is null ? null : Weapon(building.Weapon);
            building.GrantsUnitDef = building.GrantsUnit is null ? null : Unit(building.GrantsUnit);
            building.RequiresDefs = building.Requires.Select(Building).ToArray();
            CheckFactions(building);
        }
        foreach (FactionDef faction in Factions)
        {
            Unit(faction.SpecialUnit);
            PalacePower power = faction.PalacePower;
            power.UnitDef = power.Unit is null ? null : Unit(power.Unit);
            power.WeaponDef = power.Weapon is null ? null : Weapon(power.Weapon);
            CheckReinforcements(faction);
        }
        foreach (UnitCount start in Rules.Start.Units)
        {
            Unit(start.Unit);
        }
        if (Rules.Trenches is { } trenches && (trenches.DigTicks is < 1 or > byte.MaxValue || trenches.MaxTiles < 1
            || trenches.FullDamageFrom.Any(kind => Weapons.All(weapon => weapon.Kind != kind))))
        {
            throw new InvalidDataException("The trenches have an impossible time or length, or name an unknown kind of weapon.");
        }
    }

    private void CheckFactions(ProducedItem item)
    {
        foreach (string faction in item.Factions)
        {
            Faction(faction);
        }
    }

    private void CheckReinforcements(FactionDef faction)
    {
        if (faction.Reinforcements is not { } rules)
        {
            return;
        }
        if (rules.IntervalTicks <= 0 || rules.WarningTicks < 0 || rules.WarningTicks > Math.Min(rules.FirstTicks, rules.IntervalTicks)
            || rules.Packages.Any(package => package.Weight <= 0 || package.Units.Any(entry => entry.Count <= 0))
            || !rules.Packages.Any(package => package.NotBeforeTicks <= rules.FirstTicks - rules.WarningTicks))
        {
            throw new InvalidDataException($"The reinforcements of '{faction.Id}' have an impossible time, weight or count.");
        }
        foreach (UnitCount entry in rules.Packages.SelectMany(package => package.Units))
        {
            if (!Unit(entry.Unit).IsFor(faction))
            {
                throw new InvalidDataException($"'{faction.Id}' cannot be sent '{entry.Unit}'.");
            }
        }
    }
}
