using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>Asks before a building is sold. The match goes on meanwhile, so it only takes a little room at the top.</summary>
internal partial class SellPrompt(Hud hud) : PanelContainer
{
    private readonly Label _title = HudStyle.Label(size: 22, color: HudStyle.Accent);
    private readonly Label _detail = HudStyle.Label();

    public override void _Ready()
    {
        Visible = false;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        AddChild(row);
        row.AddChild(HudStyle.Picture(HudStyle.Icon("sell"), 36));
        var texts = new VBoxContainer();
        texts.AddChild(_title);
        texts.AddChild(_detail);
        row.AddChild(texts);
        Add("hud.confirm.sell.yes", Sell);
        Add("hud.confirm.no", () => hud.Match.Selling = 0);

        void Add(string key, Action pressed)
        {
            Button button = HudStyle.Button(hud, Loc.T(key), pressed);
            button.CustomMinimumSize = new Vector2(90, 40);
            button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(button);
        }
    }

    public override void _Process(double delta)
    {
        if (hud.Match.Selling == 0)
        {
            Visible = false;
            return;
        }
        // The building may be destroyed or captured while the player thinks.
        if (!hud.CanCommand || hud.World.FindBuilding(hud.Match.Selling) is not Building building || building.Owner != hud.Session.LocalSeat)
        {
            hud.Match.Selling = 0;
            Visible = false;
            return;
        }
        _title.Text = Loc.T("hud.confirm.sell.title", HudStyle.BuildingName(building.Def.Id));
        int refund = hud.Sim.SellRefund(building);
        _detail.Text = refund > 0 ? Loc.T("hud.confirm.sell.detail", refund) : Loc.T("hud.confirm.sell.worthless");
        Visible = true;
        ResetSize();
    }

    private void Sell()
    {
        hud.Submit(GameCommand.Building(CommandType.SellBuilding, hud.Session.LocalSeat, hud.Match.Selling));
        hud.Match.Selling = 0;
    }
}
