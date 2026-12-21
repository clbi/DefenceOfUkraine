using Godot;
using Sandbreaker.Game.App;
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

    /// <summary>Short text at the end of a seat, such as the ready mark in a lobby.</summary>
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
        foreach (SeatRow row in _rows)
        {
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
        grid.Add(MenuUi.Label(Loc.T("menu.setup.sand_beast")));
        _beast = grid.Add(MenuUi.Switch(true, Setup.SetSandBeast));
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
    private Panel _swatch = null!;
    private TextureRect _symbol = null!;
    private Label _name = null!;
    private OptionButton _kind = null!;
    private TextureRect _emblem = null!;
    private OptionButton _faction = null!;
    private OptionButton _color = null!;
    private OptionButton _team = null!;
    private OptionButton _start = null!;
    private Label _status = null!;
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

        _swatch = row.Add(new Panel { CustomMinimumSize = new Vector2(48, 48) });
        _symbol = _swatch.Add(MenuUi.Icon("symbols/ring", 32));
        _symbol.Position = new Vector2(8, 8);
        _name = row.Add(MenuUi.Label("").Wide(1.3f));
        _name.ClipText = true;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _kind = row.Add(MenuUi.Options([], -1, index => Setup.SetKind(Seat, _kinds[index])).Wide(1.3f));

        _emblem = row.Add(MenuUi.Icon("factions/halcyon", 48));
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
        _status = row.Add(MenuUi.Label(""));
        _choices = [_swatch, _emblem, _faction, _color, _team, _start];
    }

    public void Refresh()
    {
        Visible = Seat < Setup.Map.MaxPlayers;
        SeatSettings settings = Setup.Settings.Seats[Seat];
        SeatKind kind = Setup.KindOf(Seat);
        bool used = kind is not (SeatKind.Open or SeatKind.Closed);

        RefreshKind(kind);
        _name.Text = kind == SeatKind.Human ? settings.Name : Loc.T(KindKey(kind));
        _name.Visible = !_kind.Visible || kind == SeatKind.Human;
        _name.SelfModulate = used ? Colors.White : MenuTheme.Muted;

        foreach (Control choice in _choices)
        {
            // Hidden with transparency, so that the columns stay in line.
            choice.Modulate = used ? Colors.White : Colors.Transparent;
        }
        PlayerPalette.Entry look = PlayerPalette.Entries[settings.Color];
        var swatch = new StyleBoxFlat { BgColor = look.Color };
        swatch.SetCornerRadiusAll(3);
        _swatch.AddThemeStyleboxOverride("panel", swatch);
        _symbol.Texture = look.Symbol;
        _symbol.SelfModulate = look.Color.Luminance > 0.5f ? Colors.Black : Colors.White;
        _emblem.Texture = MenuUi.Art($"factions/{App.App.Instance.Content.Data.Factions[settings.Faction].Id}");

        _faction.Selected = settings.Faction;
        _color.Selected = settings.Color;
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

        (_status.Text, _status.SelfModulate) = Status(Seat);
        _status.Visible = _status.Text.Length > 0;
    }

    private void RefreshKind(SeatKind kind)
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
        _kind.Selected = kinds.ToList().IndexOf(kind);
    }

    private static string KindKey(SeatKind kind) => kind switch
    {
        SeatKind.Open => "menu.seat.open",
        SeatKind.Closed => "menu.seat.closed",
        SeatKind.Human => "menu.seat.human",
        SeatKind.AiEasy => "menu.seat.ai_easy",
        SeatKind.AiNormal => "menu.seat.ai_normal",
        _ => "menu.seat.ai_hard",
    };
}
