using System.Globalization;
using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Menus;

/// <summary>Saved matches, newest first.</summary>
public partial class ReplaysScreen : MenuScreen
{
    private VBoxContainer _list = null!;
    private Label _message = null!;

    protected override string Title => Loc.T("menu.replays.title");

    protected override void Build()
    {
        VBoxContainer panel = Body.Add(new PanelContainer().Tall()).Add(new VBoxContainer());
        ScrollContainer scroll = panel.Add(new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        }.Tall());
        _list = scroll.Add(new VBoxContainer().Wide());
        _message = Footer.Add(MenuUi.Label(""));
        _message.SelfModulate = MenuTheme.Bad;

        string folder = ProjectSettings.GlobalizePath($"user://{ReplayFile.Folder}");
        IEnumerable<(string Path, ReplayHeader Header)> replays = Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*" + ReplayFile.Extension)
                .Select(path => (path, ReadHeader(path)))
                .Where(item => item.Item2?.Game == App.App.Instance.Edition.Id)
                .Select(item => (item.path, item.Item2!))
                .OrderByDescending(item => item.Item2.SavedAt)
            : [];
        foreach ((string path, ReplayHeader header) in replays)
        {
            AddRow(path, header);
        }
        ShowEmptyText();
    }

    private void AddRow(string path, ReplayHeader header)
    {
        PanelContainer panel = _list.Add(new PanelContainer { ThemeTypeVariation = MenuTheme.RowPanel });
        HBoxContainer row = panel.Add(new HBoxContainer());
        VBoxContainer texts = row.Add(new VBoxContainer().Wide());
        texts.AddThemeConstantOverride("separation", 4);

        string map = App.App.Instance.Context.FindMap(header.Settings.MapId) is { } known
            ? MatchSetupView.MapName(known)
            : header.Settings.MapId;
        string date = header.SavedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        string length = $"{(int)header.Length.TotalMinutes}:{header.Length.Seconds:00}";
        texts.Add(MenuUi.Label(Loc.T("menu.replays.info", date, map, length)));

        HBoxContainer players = texts.Add(new HBoxContainer());
        foreach (SeatSettings seat in header.Settings.Seats.Where(seat => seat.Controller != Controller.Empty))
        {
            PlayerPalette.Entry look = PlayerPalette.Entries[seat.Color % PlayerPalette.Entries.Count];
            players.Add(MenuUi.Icon($"symbols/{look.SymbolId}", 20, look.Color));
            string name = seat.Name.Length > 0 ? seat.Name : Loc.T(SeatRow.KindKey(seat.Controller switch
            {
                Controller.AiEasy => SeatKind.AiEasy,
                Controller.AiNormal => SeatKind.AiNormal,
                _ => SeatKind.AiHard,
            }));
            players.Add(MenuUi.Label(
                seat.Team == header.WinningTeam ? Loc.T("menu.replays.winner", name) : name, MenuTheme.MutedLabel));
        }

        if (header.Playable)
        {
            row.Add(MenuUi.Button(Loc.T("menu.replays.watch"), () => Watch(path)));
        }
        else
        {
            row.Add(MenuUi.Label(Loc.T("menu.replays.other_version"), MenuTheme.MutedLabel));
        }

        bool asked = false;
        Button delete = null!;
        delete = row.Add(MenuUi.Button(Loc.T("menu.replays.delete"), () =>
        {
            if (!asked)
            {
                asked = true;
                delete.Text = Loc.T("menu.replays.delete_sure");
                return;
            }
            Delete(path, panel);
        }));
    }

    private void Watch(string path)
    {
        try
        {
            using FileStream file = File.OpenRead(path);
            App.App.Instance.StartMatch(ReplayFile.Open(App.App.Instance.Context, file));
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            GD.PushWarning($"{path}: {error.Message}");
            _message.Text = Loc.T("menu.replays.damaged");
        }
    }

    private void Delete(string path, Control row)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"{path}: {error.Message}");
            _message.Text = Loc.T("menu.replays.delete_failed");
            return;
        }
        _list.RemoveChild(row);
        row.QueueFree();
        ShowEmptyText();
    }

    private void ShowEmptyText()
    {
        if (_list.GetChildCount() == 0)
        {
            _list.Add(MenuUi.Paragraph(Loc.T("menu.replays.none")));
        }
    }

    private static ReplayHeader? ReadHeader(string path)
    {
        try
        {
            using FileStream file = File.OpenRead(path);
            return ReplayFile.ReadHeader(App.App.Instance.Context, file);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            GD.PushWarning($"{path}: {error.Message}");
            return null;
        }
    }
}
