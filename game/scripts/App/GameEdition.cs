using Godot;

namespace Sandbreaker.Game.App;

/// <summary>
/// One of the games in this program. They share all code, and differ in balance data, maps, texts
/// and pictures. Defence of Ukraine is the main game and the others are side games. Crystals only glow and sand only drifts <see cref="InDesert"/>. <see cref="Folder"/> is where a game keeps its own, inside data, locale and assets/art.
/// </summary>
public sealed record GameEdition(string Id, string Folder, bool InDesert)
{
    private const string ArtRoot = "res://assets/art/";

    public static readonly GameEdition Sandbreaker = new("sandbreaker", "", InDesert: true);
    public static readonly GameEdition Ukraine = new("ukraine", "ukraine/", InDesert: false);

    /// <summary>The game the program is about. It starts with this one, and shows it first and largest.</summary>
    public static readonly GameEdition Main = Ukraine;
    public static readonly IReadOnlyList<GameEdition> All = [Main, Sandbreaker];

    public bool IsMain => this == Main;

    public string Name => Loc.T($"game.{Id}.name");
    public string BalanceFolder => $"res://data/{Folder}balance";
    public string MapFolder => $"res://data/{Folder}maps";
    public string CampaignFolder => $"res://data/{Folder}campaign";
    public string ArtManifest => $"{ArtRoot}{Folder}art_manifest.json";

    public static GameEdition? Find(string id) => All.FirstOrDefault(edition => edition.Id == id);

    /// <summary>Path of a picture in assets/art: this game's own, or else the shared one.</summary>
    public string ArtPath(string file) => HasOwnArt(file) ? $"{ArtRoot}{Folder}{file}" : ArtRoot + file;

    public bool HasOwnArt(string file) => ResourceLoader.Exists($"{ArtRoot}{Folder}{file}");
}
