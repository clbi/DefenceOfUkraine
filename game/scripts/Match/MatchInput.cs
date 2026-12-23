using Godot;
using Sandbreaker.Game.Audio;
using Sandbreaker.Game.Hud;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>Turns mouse and keyboard on the map into selections and commands.</summary>
public sealed class MatchInput(
    IMatchSession session, Motion motion, MapCamera camera, Selection selection, OrderPlanner planner, EffectList markers)
{
    private const float DragThreshold = 6;
    private const ulong DoublePressMs = 400;
    private const float TilePixels = TerrainView.TilePixels;

    private Vector2? _pressed;
    private Vector2I? _digFrom;
    private Vector2 _pointer;
    private bool _panning;
    private int _lastGroup;
    private ulong _lastGroupPress;
    private string _cursor = "";

    public PointerMode Mode { get; private set; }

    /// <summary>What is being placed in <see cref="PointerMode.Place"/>.</summary>
    public BuildingDef? Placing { get; private set; }

    /// <summary>The building the player is asked about selling, or 0. The HUD asks and gives the order.</summary>
    public int Selling { get; set; }

    /// <summary>The box being dragged, in world pixels.</summary>
    public Rect2? DragBox { get; private set; }

    /// <summary>The tiles that would be dug in <see cref="PointerMode.Dig"/>.</summary>
    public IReadOnlyList<int> Trench { get; private set; } = [];

    /// <summary>Unit or building under the pointer, or 0.</summary>
    public int Hovered { get; private set; }

    /// <summary>Pointer position in world pixels, or null while it is over the HUD.</summary>
    public Vector2? PointerWorld { get; private set; }

    private World World => session.Simulation.World;
    private int Seat => session.LocalSeat;

    /// <summary>Top left tile of the building being placed.</summary>
    public Vector2I PlacingTile
    {
        get
        {
            Vector2 half = new Vector2(Placing!.Width - 1, Placing.Height - 1) * (TilePixels / 2);
            return Motion.ToTile((PointerWorld ?? Vector2.Zero) - half);
        }
    }

    public void SetMode(PointerMode mode, BuildingDef? building)
    {
        Mode = mode == PointerMode.Place && building is null ? PointerMode.Select : mode;
        Placing = Mode == PointerMode.Place ? building : null;
        _pressed = null;
        _digFrom = null;
        Trench = [];
        DragBox = null;
    }

    /// <summary>Runs every frame, also when the pointer rests.</summary>
    public void Update(Vector2 pointer, bool overHud, Vector2I scrolling)
    {
        _pointer = pointer;
        Vector2 world = camera.ToWorld(pointer);
        PointerWorld = overHud ? null : world;
        Hovered = overHud ? 0 : selection.UnitAt(world)?.Id ?? selection.BuildingAt(world)?.Id ?? 0;

        if (_pressed is { } start)
        {
            // The press is kept in world pixels, so that the box holds still while the map scrolls.
            DragBox = (world - start).Length() > DragThreshold * camera.ScreenUnit ? new Rect2(start, world - start).Abs() : null;
            if (!Input.IsMouseButtonPressed(MouseButton.Left))
            {
                Release();
            }
        }
        if (Mode == PointerMode.Dig)
        {
            AimTrench(world, overHud);
        }
        else if (Mode == PointerMode.Rally && !planner.CanSetRally)
        {
            SetMode(PointerMode.Select, null);
        }
        if (_panning && !Input.IsMouseButtonPressed(MouseButton.Middle))
        {
            _panning = false;
        }
        ShowCursor(CursorName(world, overHud, scrolling));
    }

    /// <summary>Returns true when the event was used.</summary>
    public bool Handle(InputEvent input) => input switch
    {
        InputEventMouseButton button => HandleButton(button),
        InputEventMouseMotion move when _panning => Pan(move),
        InputEventKey { Pressed: true, Echo: false } key => HandleKey(key),
        _ => false,
    };

    /// <summary>Same as a right click at this place.</summary>
    public void OrderAt(Vector2 world)
    {
        // Either button sets the rally point, since a right click does it without the mode too.
        bool gives = Mode is PointerMode.Select or PointerMode.Rally;
        if (Mode != PointerMode.Select)
        {
            SetMode(PointerMode.Select, null);
        }
        if (gives)
        {
            Give(planner.PlanAt(world), world);
        }
    }

    /// <summary>Gives the pointer back to the menus.</summary>
    public static void ResetCursor() => Input.SetCustomMouseCursor(null);

    private bool Pan(InputEventMouseMotion move)
    {
        camera.Drag(move.Relative);
        return true;
    }

    private bool HandleButton(InputEventMouseButton button)
    {
        Vector2 world = camera.ToWorld(button.Position);
        switch (button.ButtonIndex)
        {
            case MouseButton.WheelUp when button.Pressed:
                camera.ZoomBy(1, button.Position);
                return true;
            case MouseButton.WheelDown when button.Pressed:
                camera.ZoomBy(-1, button.Position);
                return true;
            case MouseButton.Middle:
                _panning = button.Pressed;
                return true;
            case MouseButton.Right when button.Pressed:
                OrderAt(world);
                return true;
            case MouseButton.Left when button.Pressed:
                Press(world, button);
                return true;
            case MouseButton.Left when _digFrom is not null:
                AimTrench(world, false);
                Dig(world, button.ShiftPressed);
                return true;
            case MouseButton.Left when _pressed is not null:
                _pointer = button.Position;
                Release();
                return true;
            default:
                return false;
        }
    }

    private void Press(Vector2 world, InputEventMouseButton button)
    {
        if (button.AltPressed)
        {
            Vector2I place = Motion.ToWorld(world.Clamp(Vector2.Zero, camera.MapSize - Vector2.One));
            session.SendBeacon(place.X, place.Y);
            return;
        }
        switch (Mode)
        {
            case PointerMode.Select when button.DoubleClick:
                SelectAlike(world);
                break;
            case PointerMode.Select:
                _pressed = world;
                break;
            case PointerMode.AttackMove:
                Give(planner.PlanAttackMove(world), world);
                KeepMode(button.ShiftPressed);
                break;
            case PointerMode.Place:
                Place(button.ShiftPressed);
                break;
            case PointerMode.Dig:
                _digFrom = Motion.ToTile(world);
                break;
            case PointerMode.Sell when OwnBuildingAt(world) is { } building:
                Selling = building.Id;
                GameAudio.Instance.Play("ui_click");
                break;
            case PointerMode.Repair:
                Repair(world);
                break;
            case PointerMode.PalaceTarget:
                FirePalace(world);
                break;
            case PointerMode.Rally:
                OrderAt(world);
                break;
        }
    }

    private void Release()
    {
        Vector2 start = _pressed!.Value;
        Vector2 end = camera.ToWorld(_pointer);
        bool dragged = (end - start).Length() > DragThreshold * camera.ScreenUnit;
        _pressed = null;
        DragBox = null;
        if (dragged)
        {
            Select(selection.OwnUnitsIn(new Rect2(start, end - start).Abs()));
            return;
        }

        Unit? unit = selection.UnitAt(end);
        // Ctrl+click takes all of the same type in view, like a double click. Shift adds them.
        if (unit?.Owner == Seat && (Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Meta)))
        {
            Select(selection.SameTypeIn(unit, camera.View));
            return;
        }
        // A second click on a selected construction vehicle unfolds it.
        if (unit is { Def.DeployDef: not null } && selection.Ids is [int only] && only == unit.Id && unit.Owner == Seat)
        {
            Give(planner.PlanDeploy([unit]), end);
            return;
        }
        int id = unit?.Id ?? selection.BuildingAt(end)?.Id ?? 0;
        Select(id == 0 ? [] : [id]);
    }

    private void Select(List<int> ids)
    {
        bool shift = Input.IsKeyPressed(Key.Shift);
        if (shift && ids.All(id => World.FindUnit(id)?.Owner == Seat))
        {
            selection.Extend(ids);
        }
        else
        {
            selection.Set(ids);
        }
        if (ids.Count > 0)
        {
            AnswerSelection();
        }
    }

    private void SelectAlike(Vector2 world)
    {
        if (selection.UnitAt(world) is { } unit && unit.Owner == Seat)
        {
            selection.Set(selection.SameTypeIn(unit, camera.View));
            AnswerSelection();
        }
        else if (OwnBuildingAt(world) is { } building && planner.HasRally(building.Def))
        {
            session.Submit(GameCommand.Building(CommandType.SetPrimary, Seat, building.Id));
            GameAudio.Instance.Play("command_select");
        }
    }

    private void AnswerSelection()
    {
        GameAudio.Instance.Play("command_select");
        if (selection.OwnUnits.FirstOrDefault() is { } unit)
        {
            GameAudio.Instance.Play($"voice_{OrderPlanner.CrewOf(unit.Def)}_select");
        }
    }

    /// <summary>Sends a plan and answers at once, long before the simulation gets to it.</summary>
    private void Give(OrderPlan plan, Vector2 world)
    {
        if (plan.Commands.Count == 0)
        {
            return;
        }
        foreach (GameCommand command in plan.Commands)
        {
            session.Submit(command);
        }
        if (plan.Marker is not null)
        {
            markers.Play(ArtLibrary.Instance.Markers[plan.Marker], world);
        }
        GameAudio.Instance.Play(plan.Marker switch
        {
            "order_attack" => "command_attack",
            "order_harvest" => "command_harvest",
            _ => "command_move",
        });
        if (plan.Voice is not null && GameAudio.Instance.Has(plan.Voice))
        {
            GameAudio.Instance.Play(plan.Voice);
        }
    }

    private void Place(bool keep)
    {
        Vector2I tile = PlacingTile;
        if (!session.Simulation.CanPlace(Seat, Placing!, tile.X, tile.Y))
        {
            GameAudio.Instance.Play("ui_error");
            GameAudio.Instance.Play("voice_building_placement_blocked");
            return;
        }
        session.Submit(GameCommand.Production(CommandType.PlaceBuilding, Seat, Placing!.Index, tile.X, tile.Y));
        GameAudio.Instance.Play("ui_click");
        KeepMode(keep);
    }

    private void AimTrench(Vector2 world, bool overHud)
    {
        if (!planner.CanDig)
        {
            SetMode(PointerMode.Select, null);
            return;
        }
        Vector2I tile = Motion.ToTile(world);
        Trench = overHud && _digFrom is null ? [] : planner.TrenchBetween(_digFrom ?? tile, tile);
        if (_digFrom is not null && !Input.IsMouseButtonPressed(MouseButton.Left))
        {
            Dig(world, Input.IsKeyPressed(Key.Shift));
        }
    }

    private void Dig(Vector2 world, bool keep)
    {
        if (_digFrom is null)
        {
            return;
        }
        _digFrom = null;
        OrderPlan plan = planner.PlanDig(Trench);
        if (plan.Commands.Count == 0)
        {
            GameAudio.Instance.Play("ui_error");
            return;
        }
        Give(plan, world);
        KeepMode(keep);
    }

    private void Repair(Vector2 world)
    {
        if (OwnBuildingAt(world) is { } building)
        {
            session.Submit(GameCommand.Building(CommandType.ToggleRepair, Seat, building.Id));
            GameAudio.Instance.Play("ui_toggle");
        }
        else if (selection.UnitAt(world) is { Def.IsVehicle: true } unit && unit.Owner == Seat)
        {
            session.Submit(GameCommand.Units(CommandType.Repair, Seat, [unit.Id]));
            GameAudio.Instance.Play("command_move");
        }
    }

    private void FirePalace(Vector2 world)
    {
        Vector2I tile = Motion.ToTile(world);
        if (!planner.CanCommand || !World.InBounds(tile.X, tile.Y))
        {
            return;
        }
        session.Submit(new GameCommand { Type = CommandType.FirePalace, Seat = Seat, X = tile.X, Y = tile.Y });
        markers.Play(ArtLibrary.Instance.Markers["order_attack"], world);
        GameAudio.Instance.Play("command_attack");
        SetMode(PointerMode.Select, null);
    }

    /// <summary>Shift keeps a mode going for more clicks.</summary>
    private void KeepMode(bool keep)
    {
        if (!keep)
        {
            SetMode(PointerMode.Select, null);
        }
    }

    private bool HandleKey(InputEventKey key)
    {
        int digit = (int)key.PhysicalKeycode - (int)Key.Key0;
        if (digit is >= 1 and <= 9)
        {
            UseGroup(digit, key);
            return true;
        }
        if (key.CtrlPressed || key.AltPressed || key.MetaPressed)
        {
            return false;
        }
        switch (key.Keycode)
        {
            case Key.A when selection.OwnUnits.Any(unit => unit.Def.WeaponDef is not null):
                SetMode(PointerMode.AttackMove, null);
                return true;
            case Key.S when planner.CanCommand && selection.OwnUnits.Any():
                session.Submit(GameCommand.Units(CommandType.Stop, Seat, selection.OwnUnits.Select(unit => unit.Id)));
                GameAudio.Instance.Play("command_stop");
                return true;
            case Key.D:
                Give(planner.PlanDeploy([.. selection.OwnUnits]), Vector2.Zero);
                return true;
            case Key.T when planner.CanDig:
                SetMode(PointerMode.Dig, null);
                return true;
            case Key.G when planner.CanSetRally:
                SetMode(PointerMode.Rally, null);
                return true;
            case Key.Q when planner.CanCommand:
                SelectArmy();
                return true;
            case Key.R when planner.CanCommand:
                ToggleMode(PointerMode.Repair);
                return true;
            case Key.Delete when planner.CanCommand:
                Sell();
                return true;
            case Key.H:
                GoHome();
                return true;
            default:
                return false;
        }
    }

    private void SelectArmy()
    {
        List<int> army = selection.Army();
        if (army.Count > 0)
        {
            selection.Set(army);
            AnswerSelection();
        }
    }

    /// <summary>Asks about the selected building. Without one, the next click picks what to sell.</summary>
    private void Sell()
    {
        if (selection.OwnBuilding is { } building)
        {
            Selling = building.Id;
            GameAudio.Instance.Play("ui_click");
        }
        else
        {
            ToggleMode(PointerMode.Sell);
        }
    }

    private void ToggleMode(PointerMode mode)
    {
        SetMode(Mode == mode ? PointerMode.Select : mode, null);
        GameAudio.Instance.Play("ui_click");
    }

    private void UseGroup(int number, InputEventKey key)
    {
        if (key.CtrlPressed || key.MetaPressed)
        {
            selection.SaveGroup(number);
            GameAudio.Instance.Play("command_group_assign");
            return;
        }
        List<int> members = selection.Group(number);
        if (members.Count == 0)
        {
            return;
        }
        if (key.ShiftPressed)
        {
            selection.Set(selection.OwnUnits.Select(unit => unit.Id).Concat(members));
        }
        else
        {
            selection.Set(members);
        }
        AnswerSelection();
        ulong now = Time.GetTicksMsec();
        if (_lastGroup == number && now - _lastGroupPress < DoublePressMs && selection.Center() is { } center)
        {
            camera.CenterOn(center);
        }
        (_lastGroup, _lastGroupPress) = (number, now);
    }

    /// <summary>Shows the own base, or the construction vehicle before there is one.</summary>
    private void GoHome()
    {
        Building? hub = World.Buildings.Where(building => building.Owner == Seat)
            .MinBy(building => building.Def.Role == BuildingRole.FabricationHub ? 0 : 1);
        if (hub is not null)
        {
            camera.CenterOn(Motion.ToPixels(hub.CenterX, hub.CenterY));
        }
        else if (World.Units.Where(unit => unit.Owner == Seat).MinBy(unit => unit.Def.DeployDef is null ? 1 : 0) is { } unit)
        {
            camera.CenterOn(motion.PositionOf(unit));
        }
    }

    private Building? OwnBuildingAt(Vector2 world) =>
        selection.BuildingAt(world) is { } building && building.Owner == Seat && planner.CanCommand ? building : null;

    private string CursorName(Vector2 world, bool overHud, Vector2I scrolling)
    {
        if (scrolling != Vector2I.Zero)
        {
            string direction = (scrolling.Y < 0 ? "n" : scrolling.Y > 0 ? "s" : "") + (scrolling.X < 0 ? "w" : scrolling.X > 0 ? "e" : "");
            return $"scroll_{direction}";
        }
        if (overHud || DragBox is not null)
        {
            return "default";
        }
        if (Input.IsKeyPressed(Key.Alt))
        {
            return "ping";
        }
        switch (Mode)
        {
            case PointerMode.AttackMove:
                return planner.PlanAttackMove(world).Cursor;
            case PointerMode.Place:
                return "default";
            case PointerMode.Sell:
                return OwnBuildingAt(world) is null ? "forbidden" : "sell";
            case PointerMode.Repair:
                return OwnBuildingAt(world) is null && selection.UnitAt(world) is not { Def.IsVehicle: true } ? "forbidden" : "repair";
            case PointerMode.PalaceTarget:
                return "attack";
            case PointerMode.Dig:
                return planner.PlanDig(Trench).Cursor;
        }
        string order = planner.PlanAt(world).Cursor;
        int owner = World.FindUnit(Hovered)?.Owner ?? World.FindBuilding(Hovered)?.Owner ?? -1;
        bool selectable = owner >= 0 && (order == "default" || (order == "move" && World.AreAllies(Seat, owner)));
        return selectable ? "select" : order;
    }

    private void ShowCursor(string name)
    {
        if (_cursor == name)
        {
            return;
        }
        _cursor = name;
        CursorLook look = ArtLibrary.Instance.Cursors[name];
        // The HUD uses the arrow and the hand, so all shapes get the same picture.
        Input.SetCustomMouseCursor(look.Image, Input.CursorShape.Arrow, look.Hotspot);
    }
}
