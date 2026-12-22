using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Game.Hud;

/// <summary>Name, price and requirements of the card under the mouse, shown left of the sidebar.</summary>
internal partial class CardTooltip(Hud hud) : PanelContainer
{
    private readonly Label _name = HudStyle.Label(size: 20, color: HudStyle.Accent);
    private readonly Label _facts = HudStyle.Label(size: 16);
    private readonly Label _requires = HudStyle.Label(size: 16, color: HudStyle.Danger);
    private readonly Label _description = HudStyle.Label(size: 16, color: HudStyle.Muted);
    private readonly Label _hint = HudStyle.Label(size: 14, color: HudStyle.Muted);
    private BuildCard? _card;

    public override void _Ready()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(320, 0);
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(column);
        foreach (Label label in new[] { _name, _facts, _requires, _description, _hint })
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            column.AddChild(label);
        }
    }

    public void ShowFor(BuildCard card)
    {
        _card = card;
        Visible = true;
        Refresh();
    }

    public void HideFor(BuildCard card)
    {
        if (_card == card)
        {
            _card = null;
            Visible = false;
        }
    }

    public override void _Process(double delta)
    {
        if (_card is not null)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        int seat = hud.Seat;
        if (_card is null || seat < 0)
        {
            Visible = false;
            return;
        }
        _name.Text = _card.DisplayName;
        _facts.Text = Facts(_card, seat);
        string missing = Missing(_card, seat);
        _requires.Text = missing.Length > 0 ? Loc.T("hud.tooltip.requires", missing) : Loc.T("hud.tooltip.unavailable");
        _requires.Visible = !_card.IsUnlocked(seat);
        _description.Text = Loc.T($"hud.about.{_card.Definition.Id}");
        _hint.Text = Loc.T(_card.Kind switch
        {
            CardKind.Building => "hud.tooltip.hint_building",
            CardKind.Unit => "hud.tooltip.hint_unit",
            _ => "hud.tooltip.hint_spaceport",
        });
        ResetSize();
        Vector2 area = hud.CanvasSize;
        Position = new Vector2(
            area.X - hud.SidebarWidth - Size.X - 8,
            Mathf.Clamp(_card.GlobalPosition.Y, 8, Math.Max(8, area.Y - Size.Y - 8)));
    }

    private string Facts(BuildCard card, int seat)
    {
        var facts = new List<string> { Loc.T("hud.tooltip.cost", card.Cost(seat)) };
        switch (card.Kind)
        {
            case CardKind.Spaceport:
                facts.Add(Loc.T("hud.tooltip.delivery", HudStyle.Clock(hud.Sim.Data.Rules.Spaceport.DeliveryTicks)));
                facts.Add(Loc.T("hud.tooltip.factory_price", hud.Sim.CostOf(seat, (UnitDef)card.Definition)));
                break;
            case CardKind.Unit:
                facts.Add(Loc.T("hud.tooltip.time", HudStyle.Clock(hud.Sim.BuildTicksOf(seat, (UnitDef)card.Definition))));
                facts.Add(Queue(seat, ((UnitDef)card.Definition).ProducerDef!));
                break;
            default:
                var building = (BuildingDef)card.Definition;
                facts.Add(Loc.T("hud.tooltip.time", HudStyle.Clock(hud.Sim.BuildTicksOf(seat, building))));
                facts.Add(Queue(seat, hud.HubDef));
                if (building.PowerProduced > 0)
                {
                    facts.Add(Loc.T("hud.tooltip.power_produced", building.PowerProduced));
                }
                if (building.PowerUsed > 0)
                {
                    facts.Add(Loc.T("hud.tooltip.power_used", building.PowerUsed));
                }
                break;
        }
        return string.Join("   ", facts);
    }

    /// <summary>Places taken and places in all, shared by everything the producer makes.</summary>
    private string Queue(int seat, BuildingDef producer) =>
        Loc.T("hud.tooltip.queue", hud.Sim.QueueOf(seat, producer).Items.Count, hud.Sim.QueueLimitOf(seat, producer));

    private string Missing(BuildCard card, int seat)
    {
        IEnumerable<BuildingDef> required = card switch
        {
            { Kind: CardKind.Spaceport } => hud.Sim.Data.Buildings.Where(building => building.Role == BuildingRole.Spaceport),
            { Definition: UnitDef unit } => unit.RequiresDefs.Prepend(unit.ProducerDef!),
            { Definition: BuildingDef building } => building.RequiresDefs.Prepend(hud.HubDef),
            _ => [],
        };
        return string.Join(", ", required
            .Where(building => hud.World.Players[seat].BuildingCounts[building.Index] == 0)
            .Distinct()
            .Select(building => HudStyle.BuildingName(building.Id)));
    }
}
