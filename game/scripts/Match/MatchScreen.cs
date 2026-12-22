using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Audio;
using Sandbreaker.Game.Hud;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>Draws a running match and turns input into commands.</summary>
public partial class MatchScreen : Node2D, IMatchControl
{
    private static readonly Color Outside = new(0.04f, 0.03f, 0.03f);

    /// <summary>Steps between looks at fog, crystals and foundations.</summary>
    private const int GroundInterval = 3;

    private readonly EffectList _effects = new();
    private readonly ParticleList _particles = new();
    private readonly EffectList _markers = new();
    private readonly Motion _motion = new();
    private readonly MapCamera _camera = new();
    private Sight _sight = null!;
    private Selection _selection = null!;
    private MatchInput _input = null!;
    private OrderPlanner _planner = null!;
    private EventPlayer _events = null!;
    private MatchAmbience _ambience = null!;
    private EntityLayer _entities = null!;
    private SmokeLayer _smoke = null!;
    private LightLayer _light = null!;
    private GroundShade _shade = null!;
    private GroundShade _wind = null!;
    private OverlayLayer _overlay = null!;
    private Node2D _ground = null!;
    private Node2D _fogHolder = null!;
    private TerrainView _terrain = null!;
    private FogView _fog = null!;
    private Hud.Hud _hud = null!;
    private Simulation.Simulation? _shown;
    private int _steps;

    public required IMatchSession Session { get; init; }

    /// <summary>Where to go when the match is left. Null shows the main menu.</summary>
    public Action? OnExit { get; init; }

    public int ViewSeat
    {
        get => _sight.Seat;
        set
        {
            _sight.Seat = value;
            RefreshGround();
        }
    }

    public IReadOnlyList<int> Selection => _selection.Ids;
    public Rect2 CameraView => _camera.View;
    public PointerMode Mode => _input.Mode;
    public bool CanSetRally => _planner.CanSetRally;

    public int Selling
    {
        get => _input.Selling;
        set => _input.Selling = value;
    }

    private World World => Session.Simulation.World;

    public override void _Ready()
    {
        RenderingServer.SetDefaultClearColor(Outside);
        _sight = new Sight(Session);
        _selection = new Selection(Session, _sight, _motion);
        _planner = new OrderPlanner(Session, _sight, _selection);
        _input = new MatchInput(Session, _motion, _camera, _selection, _planner, _markers);
        _events = new EventPlayer(Session, _sight, _motion, _effects, new Pyrotechnics(_particles));
        _ambience = new MatchAmbience(Session, _sight, _motion);
        _events.Fighting += _ambience.Fighting;

        _events.Shaken += ShakeNear;

        _ground = new Node2D();
        _fogHolder = new Node2D();
        _entities = new EntityLayer(Session, _sight, _motion, _effects);
        _overlay = new OverlayLayer(Session, _sight, _motion, _selection, _planner, _input, _markers);
        AddChild(_ground);
        float drift = App.App.Instance.Edition.InDesert ? 1 : 0;
        _shade = new GroundShade(World, 1, drift);
        _wind = new GroundShade(World, 0, 0.45f * drift);
        _smoke = new SmokeLayer(_particles);
        _light = new LightLayer(Session, _sight, _motion, _particles);
        AddChild(_shade);
        AddChild(_entities);
        AddChild(_smoke);
        AddChild(_wind);
        AddChild(_light);
        AddChild(_fogHolder);
        AddChild(_overlay);
        AddChild(_camera);
        ShowSimulation();

        _hud = new Hud.Hud { Match = this };
        AddChild(_hud);
        _camera.SidebarWidth = _hud.SidebarWidth;
        _camera.MapSize = new Vector2(World.Width, World.Height) * TerrainView.TilePixels;
        _camera.CenterOn(StartPlace());
        _camera.MakeCurrent();

        Session.Stepped += AfterStep;
        Session.BeaconReceived += ShowBeacon;
        // Spectators hear the voices of the first player.
        GameAudio.Instance.VoiceFaction = World.Players[Math.Max(Session.LocalSeat, 0)].Faction.Id;
        _ambience.Start();
    }

    public override void _ExitTree()
    {
        Session.Stepped -= AfterStep;
        Session.BeaconReceived -= ShowBeacon;
        GameAudio.Instance.StopSounds();
        MatchInput.ResetCursor();
    }

    public override void _Process(double delta)
    {
        Session.Update(delta);
        if (_shown != Session.Simulation)
        {
            ShowSimulation();
        }
        bool moving = Session.State == SessionState.Running;
        // While time stands still, units rest at the end of their last step.
        _motion.Blend = moving ? Session.Interpolation : 1;
        double matchDelta = moving ? delta : 0;
        _effects.Advance(matchDelta);
        _particles.Advance((float)matchDelta);
        _shade.Advance(matchDelta);
        _wind.Advance(matchDelta);
        _fog.Advance((float)delta);
        _markers.Advance(delta);

        bool free = !_hud.IsModal;
        _camera.SidebarWidth = _hud.SidebarWidth;
        Vector2I scrolling = _camera.Advance((float)delta, free && !_hud.IsTyping, free && Settings.Current.EdgeScroll);
        Vector2 pointer = GetViewport().GetMousePosition();
        _input.Update(pointer, !free || GetViewport().GuiGetHoveredControl() is not null, scrolling);

        Rect2 view = _camera.View.GrowSide(Side.Right, _hud.SidebarWidth * _camera.ScreenUnit);
        _entities.Refresh(view, matchDelta);
        _smoke.Refresh(view);
        _light.Refresh(view, matchDelta);
        _overlay.Refresh(view, _camera.ScreenUnit, delta);
        _ambience.Advance(delta);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!_hud.IsModal && (@event is not InputEventKey || !_hud.IsTyping) && _input.Handle(@event))
        {
            GetViewport().SetInputAsHandled();
        }
    }

    public void SetMode(PointerMode mode, BuildingDef? building = null) => _input.SetMode(mode, building);
    public void CenterOn(Vector2 worldPixels) => _camera.CenterOn(worldPixels);
    public void OrderAt(Vector2 worldPixels) => _input.OrderAt(worldPixels);
    public void Play(string soundId, Vector2? worldPixels = null) => GameAudio.Instance.Play(soundId, worldPixels);

    public void Leave()
    {
        Session.Leave();
        (OnExit ?? App.App.Instance.ShowMainMenu)();
    }

    private void AfterStep()
    {
        if (_shown != Session.Simulation)
        {
            ShowSimulation();
        }
        if (World.PausedBy < 0)
        {
            _motion.AfterStep(Session.Simulation);
            _sight.AfterStep();
            _ambience.AfterStep();
        }
        _events.AfterStep();
        _selection.AfterStep();
        if (_steps++ % GroundInterval == 0)
        {
            RefreshGround();
        }
    }

    private void RefreshGround()
    {
        _terrain.Refresh();
    }

    /// <summary>Builds the map. Runs again when a reconnect replaces the simulation.</summary>
    private void ShowSimulation()
    {
        _shown = Session.Simulation;
        if (_terrain is not null)
        {
            _terrain.QueueFree();
            _fog.QueueFree();
        }
        _terrain = new TerrainView(Session.Simulation, _sight);
        _fog = new FogView(World, _sight);
        _ground.AddChild(_terrain);
        _fogHolder.AddChild(_fog);
        _motion.AfterStep(Session.Simulation);
    }

    private void ShakeNear(Vector2 place, float strength)
    {
        Rect2 view = _camera.View;
        float distance = place.DistanceTo(view.GetCenter()) / view.Size.Length();
        _camera.Shake(strength * Mathf.Clamp(1.2f - distance * 1.5f, 0, 1));
    }

    private void ShowBeacon(Beacon beacon)
    {
        _overlay.AddBeacon(Motion.ToPixels(beacon.X, beacon.Y), _entities.ColorOf(beacon.Seat));
        GameAudio.Instance.Play("ui_map_ping");
    }

    private Vector2 StartPlace()
    {
        int seat = Session.LocalSeat;
        if (seat < 0)
        {
            return _camera.MapSize / 2;
        }
        if (World.Buildings.FirstOrDefault(building => building.Owner == seat) is { } building)
        {
            return Motion.ToPixels(building.CenterX, building.CenterY);
        }
        if (World.Units.FirstOrDefault(unit => unit.Owner == seat) is { } unit)
        {
            return Motion.ToPixels(unit.X, unit.Y);
        }
        return _camera.MapSize / 2;
    }
}
