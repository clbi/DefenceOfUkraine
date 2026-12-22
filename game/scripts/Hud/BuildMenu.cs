using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Menus;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>Tabs with everything the viewed player can build.</summary>
internal partial class BuildMenu(Hud hud) : VBoxContainer
{
    private const int Columns = 3;

    private sealed record Tab(string Id, string Cameo, Func<IEnumerable<BuildCard>> Cards);

    private readonly List<(Tab Tab, Button Button, Badge Badge)> _tabs = [];
    private readonly GridContainer _grid = new() { Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _title = HudStyle.Label(size: 16, color: HudStyle.Muted);
    private int _open;
    private int _faction = -1;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 6);
        SizeFlagsVertical = SizeFlags.ExpandFill;

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 4);
        AddChild(row);
        foreach (Tab tab in MakeTabs())
        {
            int index = _tabs.Count;
            Button button = HudStyle.Button(hud, "", () => Open(index), tooltip: Loc.T($"hud.tab.{tab.Id}"));
            button.ToggleMode = true;
            button.Icon = MenuUi.Cameo(CameoOf(tab));
            button.ExpandIcon = true;
            button.AddThemeColorOverride("icon_pressed_color", Colors.White);
            button.AddThemeColorOverride("icon_hover_pressed_color", Colors.White);
            button.IconAlignment = HorizontalAlignment.Center;
            button.CustomMinimumSize = new Vector2(0, 44);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var badge = new Badge();
            button.AddChild(badge);
            badge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            row.AddChild(button);
            _tabs.Add((tab, button, badge));
        }
        AddChild(_title);

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever,
        };
        _grid.AddThemeConstantOverride("h_separation", 4);
        _grid.AddThemeConstantOverride("v_separation", 4);
        scroll.AddChild(_grid);
        AddChild(scroll);
    }

    public override void _Process(double delta)
    {
        if (hud.Seat < 0)
        {
            return;
        }
        Player player = hud.World.Players[hud.Seat];
        if (player.FactionIndex != _faction)
        {
            _faction = player.FactionIndex;
            Open(_open);
        }
        for (int i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].Badge.Set(BadgeOf(player, _tabs[i].Tab.Id));
        }
    }

    /// <summary>Opens the tab with a building that has just been finished.</summary>
    public void OpenFor(BuildingDef building) => Open(IsDefense(building) ? 1 : 0);

    private void Open(int index)
    {
        _open = index;
        for (int i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].Button.SetPressedNoSignal(i == index);
        }
        _title.Text = Loc.T($"hud.tab.{_tabs[index].Tab.Id}");
        HudStyle.Clear(_grid);
        foreach (BuildCard card in _tabs[index].Tab.Cards())
        {
            _grid.AddChild(card);
        }
    }

    private IEnumerable<Tab> MakeTabs()
    {
        GameData data = hud.Sim.Data;
        yield return new Tab("buildings", "power_plant", () => Buildings(building => !IsDefense(building)));
        yield return new Tab("defense", "cannon_turret", () => Buildings(IsDefense));
        yield return new Tab("infantry", "trooper", () => Units(unit => unit.IsInfantry));
        yield return new Tab("vehicles", "battle_tank", () => Units(unit => !unit.IsInfantry));
        yield return new Tab("spaceport", "spaceport", () =>
            data.Units.Where(unit => unit.SpaceportStock && FitsFaction(unit)).Select(unit => new BuildCard(hud, CardKind.Spaceport, unit)));

        IEnumerable<BuildCard> Buildings(Func<BuildingDef, bool> filter) =>
            data.Buildings.Where(building => building.IsBuildable && FitsFaction(building) && filter(building))
                .Select(building => new BuildCard(hud, CardKind.Building, building));

        IEnumerable<BuildCard> Units(Func<UnitDef, bool> filter) =>
            data.Units.Where(unit => unit.ProducerDef is not null && FitsFaction(unit) && filter(unit))
                .Select(unit => new BuildCard(hud, CardKind.Unit, unit));
    }

    private bool FitsFaction(ProducedItem item) => item.IsFor(hud.World.Players[hud.Seat].Faction);

    private Item CameoOf(Tab tab) =>
        hud.Sim.Data.Buildings.Concat<Item>(hud.Sim.Data.Units).First(item => item.Kind == tab.Cameo);

    private static bool IsDefense(BuildingDef building) => building.Role is BuildingRole.Turret or BuildingRole.Wall;

    /// <summary>What a tab wants to say while it is closed: something is in progress or ready.</summary>
    private Badge.Kind BadgeOf(Player player, string tab)
    {
        if (tab == "spaceport")
        {
            return player.Deliveries.Count > 0 ? Badge.Kind.Busy : Badge.Kind.None;
        }
        GameData data = hud.Sim.Data;
        var result = Badge.Kind.None;
        foreach (ProductionQueue queue in player.Queues)
        {
            if (queue.Items.Count == 0)
            {
                continue;
            }
            bool building = queue.ProducerIndex == hud.HubDef.Index;
            string owner = building
                ? IsDefense(data.Buildings[queue.Items[0]]) ? "defense" : "buildings"
                : data.Units[queue.Items[0]].IsInfantry ? "infantry" : "vehicles";
            if (owner == tab)
            {
                result = building && queue.Ready ? Badge.Kind.Ready : Badge.Kind.Busy;
            }
        }
        return result;
    }

    /// <summary>A small mark in the corner of a tab.</summary>
    private sealed partial class Badge : Control
    {
        public enum Kind { None, Busy, Ready }

        private Kind _kind;

        public Badge() => MouseFilter = MouseFilterEnum.Ignore;

        public void Set(Kind kind)
        {
            if (kind != _kind)
            {
                _kind = kind;
                QueueRedraw();
            }
        }

        public override void _Draw()
        {
            if (_kind == Kind.None)
            {
                return;
            }
            var center = new Vector2(Size.X - 9, 9);
            DrawCircle(center, 7, HudStyle.Panel);
            if (_kind == Kind.Ready)
            {
                DrawCircle(center, 5, HudStyle.Good);
            }
            else
            {
                DrawArc(center, 4, 0, Mathf.Tau, 16, HudStyle.Accent, 2.5f);
            }
        }
    }
}
