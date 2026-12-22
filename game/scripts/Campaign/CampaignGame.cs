using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.Scenario;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Campaign;

/// <summary>Campaign content, saved progress, and the way into and out of a mission.</summary>
public static class CampaignGame
{
    private const string SaveFolder = "user://campaign";

    private static readonly Dictionary<GameEdition, CampaignData> Loaded = [];

    private static GameEdition Edition => App.App.Instance.Edition;

    /// <summary>The campaigns of the game that is chosen now.</summary>
    public static CampaignData Data
    {
        get
        {
            GameEdition edition = Edition;
            if (!Loaded.TryGetValue(edition, out CampaignData? data))
            {
                data = Loaded[edition] = new CampaignData(name => GameContent.ReadText($"{edition.CampaignFolder}/{name}"));
            }
            return data;
        }
    }

    public static MapData LoadMap(CampaignRegion region) => MapData.Parse(GameContent.ReadText($"{Edition.MapFolder}/campaign/{region.Map}.json"));

    // ---- Progress ----

    /// <summary>Saved progress, or null when this campaign has not been started.</summary>
    public static CampaignProgress? LoadProgress(string faction)
    {
        string path = ProgressPath(faction);
        if (!Godot.FileAccess.FileExists(path))
        {
            return null;
        }
        try
        {
            return CampaignProgress.Parse(GameContent.ReadText(path), Data);
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            GD.PushWarning($"{path}: {error.Message}");
            return null;
        }
    }

    public static void SaveProgress(CampaignProgress progress) =>
        WriteFile(ProgressPath(progress.Faction), System.Text.Encoding.UTF8.GetBytes(progress.ToJson()));

    // ---- Missions ----

    public static void StartMission(Mission mission, CampaignProgress progress)
    {
        GameData data = App.App.Instance.Content.Data;
        MatchSettings settings = ScenarioSetup.Settings(
            mission, data, GD.Randi(), Settings.Current.PlayerName, progress.BonusCredits);
        Play(new Simulation.Simulation(data, LoadMap(mission.Region), settings, mission));
    }

    /// <summary>The mission saved in the middle of a match, or null.</summary>
    public static Mission? SavedMission(string faction)
    {
        try
        {
            return ReadSave(faction) is SavedMatch saved ? Data.Mission(saved.Settings.MissionId) : null;
        }
        catch (InvalidDataException error)
        {
            GD.PushWarning($"{MatchPath(faction)}: {error.Message}");
            return null;
        }
    }

    /// <summary>Continues the saved mission. Returns false when the file cannot be used any more.</summary>
    public static bool ResumeMission(string faction)
    {
        try
        {
            if (ReadSave(faction) is not SavedMatch saved)
            {
                return false;
            }
            Mission mission = Data.Mission(saved.Settings.MissionId);
            Play(Simulation.Simulation.Load(
                App.App.Instance.Content.Data, LoadMap(mission.Region), saved.Settings, saved.State, mission));
            return true;
        }
        catch (InvalidDataException error)
        {
            GD.PushWarning($"{MatchPath(faction)}: {error.Message}");
            DeleteSave(faction);
            return false;
        }
    }

    public static bool SaveMatch(Simulation.Simulation simulation)
    {
        var writer = new Simulation.Core.StateWriter();
        var saved = new SavedMatch
        {
            ContentHash = simulation.Data.ContentHash + simulation.Map.ContentHash,
            Settings = simulation.Settings,
            State = simulation.Save(),
        };
        saved.Sync(writer);
        return WriteFile(MatchPath(simulation.Mission!.Faction), writer.ToArray());
    }

    public static void DeleteSave(string faction)
    {
        if (Godot.FileAccess.FileExists(MatchPath(faction)))
        {
            DirAccess.RemoveAbsolute(MatchPath(faction));
        }
    }

    private static void Play(Simulation.Simulation simulation)
    {
        Mission mission = simulation.Mission!;
        var session = new LocalSession(simulation, 0);
        bool settled = false;
        session.Stepped += () =>
        {
            if (settled || !simulation.World.Finished)
            {
                return;
            }
            settled = true;
            DeleteSave(mission.Faction);
            if (IsVictory(simulation) && LoadProgress(mission.Faction) is CampaignProgress progress)
            {
                SaveProgress(progress.WithVictory(mission.Number, BonusOf(simulation)));
            }
        };
        var screen = new Match.MatchScreen { Session = session, OnExit = () => Leave(simulation) };
        App.App.Instance.Show(screen);
        screen.AddChild(new MissionMarkers { Session = session });
        screen.AddChild(new MissionOverlay { Session = session });
    }

    private static void Leave(Simulation.Simulation simulation) => App.App.Instance.Show(simulation.World.Finished
        ? new MissionResultScreen { Mission = simulation.Mission!, Victory = IsVictory(simulation) }
        : new PlanetScreen { Faction = simulation.Mission!.Faction });

    private static bool IsVictory(Simulation.Simulation simulation) =>
        simulation.World.Finished && simulation.World.WinningTeam == simulation.World.Players[0].Team;

    private static int BonusOf(Simulation.Simulation simulation) => simulation.Mission!.Def.Objectives
        .Zip(simulation.World.Scenario.Objectives)
        .Where(pair => pair.Second.Status == ObjectiveStatus.Done)
        .Sum(pair => pair.First.Bonus);

    // ---- Files ----

    private sealed class SavedMatch
    {
        private int _version = 1;
        public string ContentHash = "";
        public MatchSettings Settings = new();
        public byte[] State = [];

        public void Sync(Simulation.Core.StateSync s)
        {
            s.Int(ref _version);
            if (_version != 1)
            {
                throw new InvalidDataException("The save is from another version of the game.");
            }
            s.String(ref ContentHash);
            Settings.Sync(s);
            s.Bytes(ref State);
        }
    }

    private static SavedMatch? ReadSave(string faction)
    {
        if (!Godot.FileAccess.FileExists(MatchPath(faction)))
        {
            return null;
        }
        var saved = new SavedMatch();
        saved.Sync(new Simulation.Core.StateReader(Godot.FileAccess.GetFileAsBytes(MatchPath(faction))));
        string expected = App.App.Instance.Content.Data.ContentHash
            + LoadMap(Data.Mission(saved.Settings.MissionId).Region).ContentHash;
        return saved.ContentHash == expected
            ? saved
            : throw new InvalidDataException("The balance data or the map has changed since the save was made.");
    }

    private static string ProgressPath(string faction) => $"{SaveFolder}/{faction}.json";
    private static string MatchPath(string faction) => $"{SaveFolder}/{faction}.save";

    /// <summary>Writes beside the old file first, so that a crash never leaves half a save.</summary>
    private static bool WriteFile(string path, byte[] content)
    {
        DirAccess.MakeDirRecursiveAbsolute(SaveFolder);
        string temporary = path + ".tmp";
        using (var file = Godot.FileAccess.Open(temporary, Godot.FileAccess.ModeFlags.Write))
        {
            if (file is null || !file.StoreBuffer(content))
            {
                GD.PushWarning($"{path} could not be saved: {Godot.FileAccess.GetOpenError()}");
                return false;
            }
        }
        return DirAccess.RenameAbsolute(temporary, path) == Error.Ok;
    }
}
