using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Menus;

/// <summary>Seats to the left, map and match options to the right. Used by skirmish and lobby.</summary>
public partial class MatchSetupView : HBoxContainer
{
    private static readonly int[] Speeds = [50, 75, 100, 125, 150, 200];

    private readonly List<SeatRow> _rows = [];
    private GameContent _content = null!;
    private Label _teams = null!;
    private MapPreview _preview = null!;
    private OptionButton _map = null!;
    private Label _mapText = null!;
    private OptionButton _credits = null!;
    private OptionButton _speed = null!;
    private Button _beast = null!;

    public required IMatchSetup Setup { get; init; }

    /// <summary>Short text under the name in a seat, such as the ready mark in a lobby.</summary>
    public Func<int, (string Text, Color Color)> SeatStatus { get; init; } = _ => ("", Colors.White);

    /// <summary>Free space under the seats.</summary>
    public VBoxContainer BelowSeats { get; } = new VBoxContainer().Tall();

    public override void _Ready()
    {
        _content = App.App.Instance.Content;
        AddThemeConstantOverride("separation", 28);

        VBoxContainer left = this.Add(new VBoxContainer().Wide(2.35f));
        left.AddThemeConstantOverride("separation", 24);
        VBoxContainer seats = left.PanelBox();
        HBoxContainer heading = seats.Add(new HBoxContainer());
        heading.Add(MenuUi.Label(Loc.T("menu.setup.players"), MenuTheme.HeadingLabel).Wide());
        _teams = heading.Add(MenuUi.Label("", MenuTheme.MutedLabel));
        for (int seat = 0; seat < MatchSettings.SeatCount; seat++)
        {
            _rows.Add(seats.Add(new SeatRow { Setup = Setup, Seat = seat, Status = SeatStatus }));
        }
        left.Add(BelowSeats);

        BuildMatchPanel(this.PanelBox());
        Setup.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => Setup.Changed -= Refresh;

    /// <summary>Shows the current state of the setup.</summary>
    public void Refresh()
    {
        MatchSettings settings = Setup.Settings;
        // Closed seats are only shown while the map has places left for them.
        int free = Setup.Map.MaxPlayers - _rows.Count(row => Setup.KindOf(row.Seat) != SeatKind.Closed);
        foreach (SeatRow row in _rows)
        {
            row.Visible = Setup.KindOf(row.Seat) != SeatKind.Closed || free-- > 0;
            row.Refresh();
        }
        _teams.Text = DescribeTeams();

        _map.Selected = _content.Maps.ToList().FindIndex(map => map.Id == Setup.Map.Id);
        _mapText.Text = Loc.T("menu.setup.map_info", Setup.Map.MaxPlayers, Setup.Map.Width, Setup.Map.Height)
            + "\n" + MenuUi.TextOr(Setup.Map.DescriptionKey, "");
        _credits.Selected = _content.Data.Rules.Economy.StartingCreditOptions.ToList().IndexOf(settings.StartingCredits);
        _speed.Selected = Array.IndexOf(Speeds, settings.GameSpeedPercent);
        MenuUi.SetSwitch(_beast, settings.SandBeastEnabled);
        _map.Disabled = _credits.Disabled = _speed.Disabled = _beast.Disabled = !Setup.CanEditMatch;

        var markers = new List<StartMarker>();
        for (int start = 0; start < Setup.Map.MaxPlayers; start++)
        {
            SeatSettings? owner = settings.Seats.FirstOrDefault(
                seat => seat.Controller != Controller.Empty && seat.StartPosition == start);
            PlayerPalette.Entry? look = owner is null ? null : PlayerPalette.Entries[owner.Color];
            markers.Add(new StartMarker(look?.Symbol, look?.Color ?? Colors.White));
        }
        _preview.ShowMap(Setup.Map, markers);
    }

    public static string MapName(MapData map) => MenuUi.TextOr(map.NameKey, map.Id.Replace('-', ' ').Capitalize());

    private void BuildMatchPanel(VBoxContainer panel)
    {
        panel.Add(MenuUi.Label(Loc.T("menu.setup.map"), MenuTheme.HeadingLabel));
        _map = panel.Add(MenuUi.Options(_content.Maps.Select(MapName), 0, index => Setup.SetMap(_content.Maps[index].Id)));
        _preview = panel.Add(new MapPreview { CustomMinimumSize = new Vector2(0, 320) }.Tall());
        _preview.StartClicked += start =>
        {
            if (Setup.LocalSeat >= 0 && Setup.CanEditSeat(Setup.LocalSeat))
            {
                Setup.SetStart(Setup.LocalSeat, start);
            }
        };
        _mapText = panel.Add(MenuUi.Paragraph(""));
        _mapText.CustomMinimumSize = new Vector2(0, 124);

        IReadOnlyList<int> credits = _content.Data.Rules.Economy.StartingCreditOptions;
        GridContainer grid = panel.Add(new GridContainer { Columns = 2 });
        grid.Add(MenuUi.Label(Loc.T("menu.setup.credits")));
        _credits = grid.Add(MenuUi.Options(credits.Select(amount => $"{amount}"), 0, i => Setup.SetCredits(credits[i])).Wide());
        grid.Add(MenuUi.Label(Loc.T("menu.setup.speed")));
        _speed = grid.Add(MenuUi.Options(Speeds.Select(percent => $"{percent} %"), 0, i => Setup.SetSpeed(Speeds[i])).Wide());
        Label beast = grid.Add(MenuUi.Label(Loc.T("menu.setup.sand_beast")));
        _beast = grid.Add(MenuUi.Switch(true, Setup.SetSandBeast));
        beast.Visible = _beast.Visible = _content.Data.Rules.SandBeast is not null;
    }

    /// <summary>For example "Free for all" or "3 vs 1".</summary>
    private string DescribeTeams()
    {
        int[] sizes = Setup.Settings.Seats.Where(seat => seat.Controller != Controller.Empty)
            .GroupBy(seat => seat.Team).OrderBy(team => team.Key).Select(team => team.Count()).ToArray();
        return sizes.Length switch
        {
            < 2 => Loc.T("menu.setup.no_opponents"),
            > 2 when sizes.All(size => size == 1) => Loc.T("menu.setup.free_for_all"),
            _ => string.Join(Loc.T("menu.setup.versus"), sizes),
        };
    }
}

/// <summary>One seat: who plays it, and its faction, color, team and start position.</summary>
public partial class SeatRow : PanelContainer
{
    private TextureRect _badge = null!;
    private Control _nameIndent = null!;
    private VBoxContainer _nameBox = null!;
    private Label _name = null!;
    private OptionButton _kind = null!;
    private TextureRect _emblem = null!;
    private OptionButton _faction = null!;
    private OptionButton _color = null!;
    private OptionButton _team = null!;
    private OptionButton _start = null!;
    private Label _status = null!;
    private Button _kick = null!;
    private const int RowHeight = 64;
    private Control[] _choices = [];
    private IReadOnlyList<SeatKind> _kinds = [];

    public required IMatchSetup Setup { get; init; }
    public required int Seat { get; init; }
    public required Func<int, (string Text, Color Color)> Status { get; init; }

    public override void _Ready()
    {
        ThemeTypeVariation = MenuTheme.RowPanel;
        IReadOnlyList<FactionDef> factions = App.App.Instance.Content.Data.Factions;
        HBoxContainer row = this.Add(new HBoxContainer());

        _badge = row.Add(MenuUi.Icon($"badges/{PlayerPalette.Entries[0].Id}", RowHeight));
        // The first column holds either a list of what the seat can be, or a name with a status under it.
        HBoxContainer who = row.Add(new HBoxContainer { ClipContents = true }.Wide(1.3f));
        who.CustomMinimumSize = new Vector2(0, RowHeight);
        // The name starts where the text of a list does.
        _nameIndent = who.Add(new Control { CustomMinimumSize = new Vector2(4, 0), MouseFilter = MouseFilterEnum.Ignore });
        _nameBox = who.Add(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }.Wide());
        _nameBox.AddThemeConstantOverride("separation", -6);
        _name = _nameBox.Add(MenuUi.Label(""));
        _name.ClipText = true;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _status = _nameBox.Add(MenuUi.Label("", MenuTheme.MutedLabel));
        _status.AddThemeFontSizeOverride("font_size", 18);
        _kind = who.Add(MenuUi.Options([], -1, index => Setup.SetKind(Seat, _kinds[index])).Wide());
        _kick = who.Add(MenuUi.Button("", () => Setup.Kick(Seat)));
        _kick.Icon = MenuUi.Art("icons/cancel");
        _kick.TooltipText = Loc.T("menu.lobby.kick");
        _kick.CustomMinimumSize = new Vector2(44, 44);
        _kick.SizeFlagsVertical = SizeFlags.ShrinkCenter;

        _emblem = row.Add(MenuUi.Icon($"factions/{factions[0].Id}", RowHeight));
        _faction = row.Add(MenuUi.Options(factions.Select(faction => Loc.T($"faction.{faction.Id}.name")), 0,
            index => Setup.SetFaction(Seat, index)).Wide(1.6f));
        _color = row.Add(MenuUi.Options(PlayerPalette.Entries.Select(entry => Loc.T($"menu.color.{entry.Id}")), 0,
            index => Setup.SetColor(Seat, index)));
        _color.CustomMinimumSize = new Vector2(116, 48);
        _team = row.Add(MenuUi.Options(Enumerable.Range(1, MatchSettings.SeatCount).Select(n => Loc.T("menu.setup.team", n)), 0,
            index => Setup.SetTeam(Seat, index)));
        _team.CustomMinimumSize = new Vector2(136, 48);
        _start = row.Add(MenuUi.Options([], -1, index => Setup.SetStart(Seat, index)));
        _start.CustomMinimumSize = new Vector2(124, 48);
        // Where the faction decides the team there is nothing to choose.
        _team.Visible = !App.App.Instance.Content.Data.Rules.Teams.ByFaction;
        _choices = [_badge, _emblem, _faction, _color, _team, _start];
        foreach (Control choice in _choices)
        {
            choice.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        foreach (OptionButton list in new[] { _kind, _faction, _color, _team, _start })
        {
            list.ThemeTypeVariation = MenuTheme.QuietOption;
            // Otherwise the columns get different widths, and the lists the full size of their pictures.
            list.FitToLongestItem = false;
        }
        _kind.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddPictures(_faction, factions.Select(faction => MenuUi.Art($"factions/{faction.Id}")));
        AddPictures(_color, PlayerPalette.Entries.Select(entry => entry.Badge));
    }

    public void Refresh()
    {
        SeatSettings settings = Setup.Settings.Seats[Seat];
        SeatKind? kind = Setup.KindOf(Seat);
        bool used = kind is not (SeatKind.Open or SeatKind.Closed);

        RefreshKind(kind);
        _name.Text = kind is null ? settings.Name : Loc.T(KindKey(kind.Value));
        _nameBox.Visible = _nameIndent.Visible = !_kind.Visible;
        _kick.Visible = Setup.CanKick(Seat);
        _name.SelfModulate = used ? Colors.White : MenuTheme.Muted;

        foreach (Control choice in _choices)
        {
            // Hidden with transparency, so that the columns stay in line.
            choice.Modulate = used ? Colors.White : Colors.Transparent;
        }
        PlayerPalette.Entry look = PlayerPalette.Entries[settings.Color];
        _badge.Texture = look.Badge;
        AddThemeStyleboxOverride("panel", MenuTheme.SeatFrame(used ? look.Color : MenuTheme.Muted.Darkened(0.5f)));
        _emblem.Texture = MenuUi.Art($"factions/{App.App.Instance.Content.Data.Factions[settings.Faction].Id}");

        _faction.Selected = settings.Faction;
        _color.Selected = settings.Color;
        // The picture of the choice already stands beside the list.
        _faction.Icon = _color.Icon = null;
        _team.Selected = settings.Team;
        if (_start.ItemCount != Setup.Map.MaxPlayers)
        {
            _start.Clear();
            for (int i = 1; i <= Setup.Map.MaxPlayers; i++)
            {
                _start.AddItem(Loc.T("menu.setup.start", i));
            }
        }
        _start.Selected = settings.StartPosition < _start.ItemCount ? settings.StartPosition : -1;
        _faction.Disabled = _color.Disabled = _team.Disabled = _start.Disabled = !used || !Setup.CanEditSeat(Seat);

        (string status, Color color) = Status(Seat);
        _status.Text = status;
        _status.AddThemeColorOverride("font_color", color);
        _status.Visible = _status.Text.Length > 0;
    }

    private static void AddPictures(OptionButton list, IEnumerable<Texture2D> pictures)
    {
        int index = 0;
        foreach (Texture2D picture in pictures)
        {
            list.SetItemIcon(index, picture);
            list.GetPopup().SetItemIconMaxWidth(index++, 40);
        }
    }

    private void RefreshKind(SeatKind? kind)
    {
        IReadOnlyList<SeatKind> kinds = Setup.KindChoices(Seat);
        if (!kinds.SequenceEqual(_kinds))
        {
            _kinds = kinds;
            _kind.Clear();
            foreach (SeatKind choice in kinds)
            {
                _kind.AddItem(Loc.T(KindKey(choice)));
            }
        }
        _kind.Visible = kinds.Count > 0;
        _kind.Selected = kind is null ? -1 : kinds.ToList().IndexOf(kind.Value);
    }

    public static string KindKey(SeatKind kind) => kind switch
    {
        SeatKind.Open => "menu.seat.open",
        SeatKind.Closed => "menu.seat.closed",
        SeatKind.AiEasy => "menu.seat.ai_easy",
        SeatKind.AiNormal => "menu.seat.ai_normal",
        _ => "menu.seat.ai_hard",
    };
}
