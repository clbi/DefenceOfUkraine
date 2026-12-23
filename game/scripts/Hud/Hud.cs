using Godot;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>Everything drawn on top of the map during a match. The match screen adds one.</summary>
public partial class Hud : CanvasLayer
{
    /// <summary>World pixels per tile.</summary>
    internal const int TilePixels = 32;

    private const double ResultsDelay = 2.5;

    private readonly Control _root = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private Sidebar _sidebar = null!;
    private ChatPanel _chat = null!;
    private PlayerList _players = null!;
    private MatchMenu _menu = null!;
    private GuideOverlay _guide = null!;
    private Alerts _alerts = null!;
    private ReplayBar? _replayBar;
    private ResultsScreen? _results;
    private double _sinceFinished;
    private bool _announced;
    private bool _watching;

    public required IMatchControl Match { get; init; }

    /// <summary>Width of the sidebar on the right in canvas units.</summary>
    public float SidebarWidth => Sidebar.PanelWidth;

    /// <summary>The player is writing a chat message. Ignore map hotkeys.</summary>
    public bool IsTyping => _chat?.IsOpen ?? false;

    /// <summary>A menu, the guide or the results cover the map. Ignore map hotkeys and edge scrolling.</summary>
    public bool IsModal => _menu?.Visible == true || _guide?.Visible == true || _results?.Visible == true;

    internal IMatchSession Session => Match.Session;
    internal Simulation.Simulation Sim => Session.Simulation;
    internal World World => Sim.World;
    internal BuildingDef HubDef { get; private set; } = null!;
    internal CardTooltip Tooltip { get; private set; } = null!;
    internal Vector2 CanvasSize => _root.Size;

    /// <summary>The player whose numbers are shown, or -1 when a spectator sees everything.</summary>
    internal int Seat => Match.ViewSeat;

    /// <summary>Not playing: a replay, or the local player has been eliminated.</summary>
    internal bool IsSpectator => Session.LocalSeat < 0 || World.Players[Session.LocalSeat].Eliminated;
    internal bool CanCommand => !IsSpectator && !World.Finished;

    /// <summary>Somebody has won, or a replay has reached its end.</summary>
    private bool IsOver => World.Finished || (Session is IReplaySession && Session.State == SessionState.Ended);

    internal bool RadarOnline => Seat < 0 || IsSpectator || (HasRadar(Seat) && !World.Players[Seat].LowPower);

    public override void _Ready()
    {
        // Above the objectives of the campaign, so that menus cover them.
        Layer = 10;
        HubDef = Sim.Data.Buildings.First(building => building.Role == BuildingRole.FabricationHub);
        Match.ViewSeat = Session.LocalSeat;
        _alerts = new Alerts(this);

        _root.Theme = HudStyle.Theme;
        _root.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        AddChild(_root);
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        AddLeftColumn();
        AddTopColumn();
        Tooltip = new CardTooltip(this);
        _sidebar = new Sidebar(this);
        _root.AddChild(_sidebar);
        _root.AddChild(Tooltip);
        _guide = new GuideOverlay(this);
        _root.AddChild(_guide);
        _menu = new MatchMenu(this);
        _root.AddChild(_menu);

        Session.Stepped += OnStepped;
        Session.ChatReceived += _chat.Show;
        Session.BeaconReceived += OnBeacon;
    }

    public override void _ExitTree()
    {
        Session.Stepped -= OnStepped;
        Session.ChatReceived -= _chat.Show;
        Session.BeaconReceived -= OnBeacon;
    }

    public override void _Process(double delta)
    {
        // The local player has just been eliminated and may now see everything.
        if (!_watching && IsSpectator)
        {
            _watching = true;
            Match.SetMode(PointerMode.Select);
            Match.ViewSeat = -1;
        }
        _players.Visible = Input.IsKeyPressed(Key.Tab) && !IsModal && !IsTyping;

        if (IsOver && _results is null)
        {
            Announce();
            _sinceFinished += delta;
            if (_sinceFinished >= ResultsDelay)
            {
                ShowResults();
            }
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }
        if (key.Keycode == Key.Escape)
        {
            OnEscape();
        }
        else if (key.Keycode == Key.F1 && (_guide.Visible || !IsModal))
        {
            _guide.Visible = !_guide.Visible;
        }
        else if (IsModal)
        {
            // Nothing below may react, for example unit hotkeys behind the menu.
        }
        else if (key.Keycode is Key.Enter or Key.KpEnter && Session.LocalSeat >= 0)
        {
            _chat.Open(key.ShiftPressed);
        }
        else if (key.Keycode == Key.P && _replayBar is not null)
        {
            _replayBar.TogglePause();
        }
        else if (key.Keycode == Key.P && CanCommand)
        {
            TogglePause();
        }
        else if (key.Keycode == Key.Space && _alerts.LastPlace is Vector2 place)
        {
            Match.CenterOn(place);
        }
        else if (key.Keycode != Key.Tab && (key.GetModifiersMask() != 0 || !_sidebar.Menu.HandleKey(key.Keycode)))
        {
            return;
        }
        GetViewport().SetInputAsHandled();
    }

    internal static Vector2 ToPixels(int worldX, int worldY) =>
        new Vector2(worldX, worldY) * TilePixels / WorldMath.TileSize;

    internal void Submit(GameCommand command) => Session.Submit(command);
    internal void TogglePause() => Submit(GameCommand.Simple(CommandType.TogglePause, Session.LocalSeat));
    internal void Leave() => Match.Leave();
    internal void ToggleMenu() => _menu.Toggle();
    internal void ShowGuide() => _guide.Visible = true;
    internal void OpenBuildMenuFor(BuildingDef building) => _sidebar.Menu.OpenFor(building);

    /// <summary>The name of a player. Without one, a mission shows the faction and other matches the seat.</summary>
    internal string NameOf(Player player) =>
        player.Name.Length > 0 ? player.Name
        : Sim.Mission is not null ? App.Loc.T($"faction.{player.Faction.Id}.name")
        : App.Loc.T("menu.setup.computer_name", player.Seat + 1);

    /// <summary>Pausing is free when no other person has to wait.</summary>
    internal bool IsOnlyHuman => World.Players.Count(player => player.IsActive && !player.IsAi) <= 1;

    /// <summary>Only the team that paused may continue.</summary>
    internal bool CanResume => CanCommand && World.PausedBy >= 0 && World.AreAllies(World.PausedBy, Session.LocalSeat);

    internal bool HasRadar(int seat) => Owns(seat, BuildingRole.Radar);

    internal bool Owns(int seat, BuildingRole role)
    {
        int[] counts = World.Players[seat].BuildingCounts;
        foreach (BuildingDef building in Sim.Data.Buildings)
        {
            if (building.Role == role && counts[building.Index] > 0)
            {
                return true;
            }
        }
        return false;
    }

    internal void ShowResults()
    {
        if (_results is null)
        {
            _results = new ResultsScreen(this);
            _root.AddChild(_results);
        }
        _results.Visible = true;
    }

    private void AddLeftColumn()
    {
        var column = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.End,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        column.AddThemeConstantOverride("separation", 10);
        _root.AddChild(column);
        column.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.LeftWide, margin: 16);
        _chat = new ChatPanel(this);
        column.AddChild(_chat);
        column.AddChild(new SelectionPanel(this) { SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin });

        // Next to the sidebar, because the campaign shows its objectives in the left corner.
        _root.AddChild(_alerts.Feed);
        _alerts.Feed.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _alerts.Feed.GrowHorizontal = Control.GrowDirection.Begin;
        _alerts.Feed.OffsetTop = 16;
        _alerts.Feed.OffsetRight = _alerts.Feed.OffsetLeft = -SidebarWidth - 16;
    }

    private void AddTopColumn()
    {
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 10);
        _root.AddChild(column);
        column.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        column.OffsetTop = 16;
        column.OffsetRight = -SidebarWidth;
        if (Session is IReplaySession replay)
        {
            _replayBar = new ReplayBar(this, replay) { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
            column.AddChild(_replayBar);
        }
        column.AddChild(new StatusBanner(this) { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter });
        column.AddChild(new SellPrompt(this) { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter });
        _players = new PlayerList(this) { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        column.AddChild(_players);
    }

    private void OnStepped() => _alerts.Update();

    private void OnBeacon(Beacon beacon)
    {
        _sidebar.Minimap.AddBeacon(beacon);
        _alerts.ShowBeacon(beacon);
    }

    private void OnEscape()
    {
        if (_results?.Visible == true)
        {
            _results.Visible = false;
        }
        else if (!_menu.Visible && _guide.Visible)
        {
            _guide.Visible = false;
        }
        else if (!_menu.Visible && Match.Selling != 0)
        {
            Match.Selling = 0;
        }
        else if (!_menu.Visible && Match.Mode != PointerMode.Select)
        {
            Match.SetMode(PointerMode.Select);
        }
        else if (_results is not null)
        {
            _results.Visible = true;
        }
        else
        {
            _menu.Toggle();
        }
    }

    private void Announce()
    {
        if (_announced)
        {
            return;
        }
        _announced = true;
        Match.SetMode(PointerMode.Select);
        if (Session.LocalSeat >= 0 && World.WinningTeam >= 0)
        {
            Match.Play(World.Players[Session.LocalSeat].Team == World.WinningTeam ? "voice_victory" : "voice_defeat");
        }
    }
}
