using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>Lets a spectator, or someone watching a replay, follow one player or see everything.</summary>
internal partial class SpectatorPanel(Hud hud) : VBoxContainer
{
    private readonly List<(int Seat, Button Button)> _buttons = [];

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 4);
        AddChild(HudStyle.Label(Loc.T("hud.spectator.title"), 16, HudStyle.Muted));
        AddRow(-1, Loc.T("hud.spectator.everyone"), null);
        foreach (Player player in hud.World.Players)
        {
            if (player.IsActive)
            {
                AddRow(player.Seat, hud.NameOf(player), player);
            }
        }
    }

    public override void _Process(double delta)
    {
        foreach ((int seat, Button button) in _buttons)
        {
            button.SetPressedNoSignal(seat == hud.Seat);
        }
    }

    private void AddRow(int seat, string text, Player? player)
    {
        Button button = HudStyle.Button(hud, "", () => Follow(seat));
        button.ToggleMode = true;
        StyleBoxFlat chosen = HudStyle.Box(HudStyle.PanelLight, HudStyle.Accent, 2);
        button.AddThemeStyleboxOverride("pressed", chosen);
        button.AddThemeStyleboxOverride("hover_pressed", chosen);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(player is null
            ? HudStyle.Picture(HudStyle.Icon("spectator"), 26)
            : HudStyle.PlayerChip(player.Color));
        Label name = HudStyle.Label(text, 17);
        name.ClipText = true;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(name);
        button.AddChild(row);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, margin: 5);
        AddChild(button);
        _buttons.Add((seat, button));
    }

    private void Follow(int seat)
    {
        hud.Match.ViewSeat = seat;
        World world = hud.World;
        Building? home = world.Buildings.Find(building => building.Owner == seat && building.Def.CountsForSurvival);
        Unit? unit = world.Units.Find(unit => unit.Owner == seat);
        if (home is not null)
        {
            hud.Match.CenterOn(Hud.ToPixels(home.CenterX, home.CenterY));
        }
        else if (unit is not null)
        {
            hud.Match.CenterOn(Hud.ToPixels(unit.X, unit.Y));
        }
    }
}
