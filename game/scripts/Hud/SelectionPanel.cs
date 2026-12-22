using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Menus;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>What is selected, with its health and the actions that are not done on the map.</summary>
internal partial class SelectionPanel(Hud hud) : PanelContainer
{
    private const int MaxTypes = 8;

    private readonly HBoxContainer _row = new();
    private readonly List<int> _shown = [];
    private Meter? _health;
    private Label? _healthText;
    private Label? _detail;
    private Button? _repair;
    private Button? _rally;
    private Label? _rallyHint;

    public override void _Ready()
    {
        Visible = false;
        _row.AddThemeConstantOverride("separation", 10);
        AddChild(_row);
    }

    public override void _Process(double delta)
    {
        int[] selection =
            [.. hud.Match.Selection.Where(id => hud.World.FindUnit(id) is not null || hud.World.FindBuilding(id) is not null)];
        if (!_shown.SequenceEqual(selection))
        {
            _shown.Clear();
            _shown.AddRange(selection);
            Rebuild();
        }
        Visible = _row.GetChildCount() > 0;
        if (Visible && _shown.Count == 1)
        {
            Update();
        }
    }

    private void Rebuild()
    {
        HudStyle.Clear(_row);
        _health = null;
        _healthText = _detail = null;
        _repair = _rally = null;
        _rallyHint = null;
        Unit[] units = [.. _shown.Select(hud.World.FindUnit).OfType<Unit>()];
        Building? building = _shown.Count == 1 ? hud.World.FindBuilding(_shown[0]) : null;
        if (building is not null)
        {
            VBoxContainer column = AddOne(building.Def, HudStyle.BuildingName(building.Def.Id), building.Owner);
            AddBuildingActions(building, column);
        }
        else if (units.Length == 1)
        {
            AddOne(units[0].Def, HudStyle.UnitName(units[0].Def.Id), units[0].Owner);
            AddUnitActions(units);
        }
        else if (units.Length > 1)
        {
            foreach (IGrouping<int, Unit> type in units.GroupBy(unit => unit.TypeIndex).OrderBy(type => type.Key).Take(MaxTypes))
            {
                Unit first = type.First();
                var column = new VBoxContainer();
                column.AddChild(Cameo(first.Def, first.Owner, new Vector2(72, 54), HudStyle.UnitName(first.Def.Id)));
                Label count = HudStyle.Label($"× {type.Count()}");
                count.HorizontalAlignment = HorizontalAlignment.Center;
                column.AddChild(count);
                _row.AddChild(column);
            }
            AddUnitActions(units);
        }
        ResetSize();
    }

    private VBoxContainer AddOne(Item item, string name, int owner)
    {
        _row.AddChild(Cameo(item, owner, new Vector2(96, 72), ""));
        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, CustomMinimumSize = new Vector2(220, 0) };
        column.AddChild(HudStyle.Label(name, 20));
        _health = new Meter { CustomMinimumSize = new Vector2(0, 8) };
        column.AddChild(_health);
        var details = new HBoxContainer();
        _healthText = HudStyle.Label(size: 15, color: HudStyle.Muted);
        _healthText.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        details.AddChild(_healthText);
        _detail = HudStyle.Label(size: 15, color: HudStyle.Accent);
        details.AddChild(_detail);
        column.AddChild(details);
        _row.AddChild(column);
        return column;
    }

    private void AddBuildingActions(Building building, VBoxContainer column)
    {
        if (building.Owner != hud.Session.LocalSeat || !hud.CanCommand)
        {
            return;
        }
        int id = building.Id;
        _repair = Action("repair", "hud.action.repair", CommandType.ToggleRepair);
        _repair.ToggleMode = true;
        if (hud.Match.CanSetRally)
        {
            _rallyHint = HudStyle.Label(size: 15, color: HudStyle.Muted);
            column.AddChild(_rallyHint);
            // Wide enough for every hint, so that the buttons stay in place when it changes.
            column.CustomMinimumSize = new Vector2(310, 0);
            _rally = AddAction(HudStyle.Button(hud, Loc.T("hud.action.rally"),
                () => hud.Match.SetMode(hud.Match.Mode == PointerMode.Rally ? PointerMode.Select : PointerMode.Rally),
                "rally", Loc.T("hud.action.rally.tooltip")));
            _rally.ToggleMode = true;
        }
        bool produces = hud.Sim.Data.Units.Any(unit => unit.ProducerDef == building.Def);
        if (produces)
        {
            Action("ready", "hud.action.primary", CommandType.SetPrimary);
        }
        AddAction(HudStyle.Button(hud, "", () => hud.Match.Selling = id, "sell", Loc.T("hud.action.sell")));

        Button Action(string icon, string text, CommandType type)
        {
            Button button = HudStyle.Button(
                hud, "", () => hud.Submit(GameCommand.Building(type, hud.Session.LocalSeat, id)), icon, Loc.T(text));
            return AddAction(button);
        }
    }

    private void AddUnitActions(Unit[] units)
    {
        int seat = hud.Session.LocalSeat;
        if (!hud.CanCommand || units.Any(unit => unit.Owner != seat))
        {
            return;
        }
        AddOrder("stop", "hud.action.stop", CommandType.Stop, units);
        AddOrder("deploy", "hud.action.deploy", CommandType.Deploy, [.. units.Where(unit => unit.Def.DeployDef is not null)]);
        AddOrder("harvest", "hud.action.return_cargo", CommandType.ReturnCargo, [.. units.Where(unit => unit.Def.IsHarvester)]);

        if (hud.Sim.Data.Rules.Trenches is not null && units.Any(unit => unit.Def.CanCapture))
        {
            AddAction(HudStyle.Button(hud, "", () => hud.Match.SetMode(PointerMode.Dig), "dig", Loc.T("hud.action.dig")));
        }

        void AddOrder(string icon, string text, CommandType type, Unit[] group)
        {
            if (group.Length > 0)
            {
                int[] ids = [.. group.Select(unit => unit.Id)];
                AddAction(HudStyle.Button(hud, "", () => hud.Submit(GameCommand.Units(type, seat, ids)), icon, Loc.T(text)));
            }
        }
    }

    private Button AddAction(Button button)
    {
        button.CustomMinimumSize = new Vector2(48, 48);
        button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _row.AddChild(button);
        return button;
    }

    private void Update()
    {
        if (hud.World.FindUnit(_shown[0]) is Unit unit)
        {
            ShowHealth(unit.Health, unit.MaxHealth);
            _detail!.Text = unit switch
            {
                { ConvertedTicks: > 0 } => Loc.T("hud.selection.converted", HudStyle.Clock(unit.ConvertedTicks + WorldMath.TicksPerSecond - 1)),
                { Def.IsHarvester: true } => Loc.T("hud.selection.cargo", unit.Cargo * 100 / unit.Def.CargoCapacity),
                { Order: UnitOrder.Dig } => Loc.T("hud.selection.digging"),
                _ when hud.Sim.IsInTrench(unit) => Loc.T("hud.selection.in_trench"),
                _ => "",
            };
        }
        else if (hud.World.FindBuilding(_shown[0]) is Building building)
        {
            ShowHealth(building.Health, building.MaxHealth);
            bool dark = building.Def.NeedsPower && hud.World.Players[building.Owner].LowPower;
            _detail!.Text = building switch
            {
                _ when dark => Loc.T("hud.selection.no_power"),
                { Repairing: true } => Loc.T("hud.selection.repairing"),
                { UnsupportedTiles: > 0 } => Loc.T("hud.selection.decaying"),
                { Primary: true } => Loc.T("hud.selection.primary"),
                _ => "",
            };
            _repair?.SetPressedNoSignal(building.Repairing);
            if (_rally is not null)
            {
                bool aiming = hud.Match.Mode == PointerMode.Rally;
                _rally.SetPressedNoSignal(aiming);
                _rallyHint!.Text = Loc.T(aiming ? "hud.selection.rally_aim"
                    : building.RallyCell >= 0 ? "hud.selection.rally_set" : "hud.selection.rally_unset");
            }
        }
        else
        {
            Visible = false;
        }
    }

    private void ShowHealth(int health, int max)
    {
        float part = health / (float)Math.Max(1, max);
        _health!.Set(part, part > 0.6f ? HudStyle.Good : part > 0.3f ? HudStyle.Warning : HudStyle.Danger);
        _healthText!.Text = $"{health}/{max}";
    }

    private Control Cameo(Item item, int owner, Vector2 size, string tooltip)
    {
        var frame = new Control { CustomMinimumSize = size, TooltipText = tooltip, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        Color team = PlayerColors.ColorOf(hud.World.Players[owner].Color);
        foreach ((bool isTeam, Color tint) in new[] { (false, Colors.White), (true, team) })
        {
            TextureRect layer = HudStyle.Picture(MenuUi.Cameo(item, isTeam), 0, tint);
            frame.AddChild(layer);
            layer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        return frame;
    }
}
