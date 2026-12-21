using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>Who won, what everyone built and lost, and how the match developed.</summary>
internal partial class ResultsScreen(Hud hud) : ColorRect
{
    private static readonly (string Id, Func<StatSample, int> Value)[] Charts =
    [
        ("harvested", sample => sample.Harvested),
        ("army", sample => sample.UnitValue),
        ("credits", sample => sample.Credits),
        ("buildings", sample => sample.BuildingCount),
    ];

    private static readonly (string Id, Func<PlayerStats, int> Value)[] Columns =
    [
        ("harvested", stats => stats.CreditsHarvested),
        ("spent", stats => stats.CreditsSpent),
        ("units_built", stats => stats.UnitsBuilt),
        ("units_lost", stats => stats.UnitsLost),
        ("units_killed", stats => stats.UnitsKilled),
        ("buildings_built", stats => stats.BuildingsBuilt),
        ("buildings_lost", stats => stats.BuildingsLost),
        ("buildings_destroyed", stats => stats.BuildingsDestroyed),
    ];

    private readonly List<Button> _chartButtons = [];
    private readonly TimelineChart _chart = new()
    {
        CustomMinimumSize = new Vector2(0, 340),
        SizeFlagsVertical = SizeFlags.ExpandFill,
    };

    public override void _Ready()
    {
        Color = new Color(0.05f, 0.035f, 0.025f, 0.9f);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(1480, 0) };
        panel.AddThemeStyleboxOverride("panel", HudStyle.Box(HudStyle.Panel, HudStyle.Border, 2, 8, 28));
        center.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 16);
        panel.AddChild(column);

        AddTitle(column);
        column.AddChild(MakeTable());
        column.AddChild(new HSeparator());
        column.AddChild(MakeChartButtons());
        column.AddChild(_chart);
        column.AddChild(MakeFooter());
        OpenChart(0);
    }

    private IEnumerable<Player> Players => hud.World.Players.Where(player => player.IsActive);

    private void AddTitle(VBoxContainer column)
    {
        World world = hud.World;
        int me = hud.Session.LocalSeat;
        string key = !world.Finished ? "hud.results.ended"
            : world.WinningTeam < 0 ? "hud.results.draw"
            : me < 0 ? "hud.results.finished"
            : world.Players[me].Team == world.WinningTeam ? "hud.results.victory"
            : "hud.results.defeat";
        Color color = key == "hud.results.victory" ? HudStyle.Good : key == "hud.results.defeat" ? HudStyle.Danger : HudStyle.Accent;
        Label title = HudStyle.Label(Loc.T(key), 52, color);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);

        string[] winners = world is { Finished: true, WinningTeam: >= 0 }
            ? [.. Players.Where(player => player.Team == world.WinningTeam).Select(player => player.Name)]
            : [];
        string length = Loc.T("hud.results.length", HudStyle.Clock(world.Tick));
        Label detail = HudStyle.Label(
            winners.Length == 0 ? length : $"{Loc.T("hud.results.winner", string.Join(", ", winners))}   {length}", 18, HudStyle.Muted);
        detail.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(detail);
    }

    private GridContainer MakeTable()
    {
        var table = new GridContainer { Columns = Columns.Length + 1 };
        table.AddThemeConstantOverride("h_separation", 18);
        table.AddThemeConstantOverride("v_separation", 10);
        table.AddChild(HudStyle.Label(Loc.T("hud.players.player"), 16, HudStyle.Muted));
        foreach ((string id, _) in Columns)
        {
            table.AddChild(Number(Loc.T($"hud.results.{id}"), 16, HudStyle.Muted));
        }
        foreach (Player player in Players)
        {
            var name = new HBoxContainer { CustomMinimumSize = new Vector2(260, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            name.AddChild(HudStyle.PlayerChip(player.Color));
            name.AddChild(HudStyle.Label(player.Name, 20));
            if (hud.World.Finished && player.Team == hud.World.WinningTeam)
            {
                name.AddChild(HudStyle.Picture(HudStyle.Icon("host"), 22, HudStyle.Warning));
            }
            table.AddChild(name);
            foreach ((_, Func<PlayerStats, int> value) in Columns)
            {
                table.AddChild(Number($"{value(player.Stats):N0}", 20, HudStyle.Text));
            }
        }
        return table;

        static Label Number(string text, int size, Color color)
        {
            Label label = HudStyle.Label(text, size, color);
            label.HorizontalAlignment = HorizontalAlignment.Right;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            return label;
        }
    }

    private HBoxContainer MakeChartButtons()
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 8);
        for (int i = 0; i < Charts.Length; i++)
        {
            int index = i;
            Button button = HudStyle.Button(hud, Loc.T($"hud.chart.{Charts[i].Id}"), () => OpenChart(index));
            button.ToggleMode = true;
            button.CustomMinimumSize = new Vector2(190, 36);
            row.AddChild(button);
            _chartButtons.Add(button);
        }
        return row;
    }

    private HBoxContainer MakeFooter()
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        row.AddThemeConstantOverride("separation", 10);
        if (hud.Session.ReplayPath is not null)
        {
            Label saved = HudStyle.Label(Loc.T("hud.results.replay_saved"), 16, HudStyle.Muted);
            saved.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(saved);
        }
        if (hud.Session.State != SessionState.HostLost)
        {
            row.AddChild(Big(HudStyle.Button(hud, Loc.T("hud.results.view_map"), () => Visible = false)));
        }
        row.AddChild(Big(HudStyle.Button(hud, Loc.T("hud.results.continue"), hud.Leave)));
        return row;

        static Button Big(Button button)
        {
            button.CustomMinimumSize = new Vector2(200, 46);
            return button;
        }
    }

    private void OpenChart(int index)
    {
        for (int i = 0; i < _chartButtons.Count; i++)
        {
            _chartButtons[i].SetPressedNoSignal(i == index);
        }
        _chart.Show(Players, Charts[index].Value);
    }
}
