using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>Everyone in the match, shown while Tab is held.</summary>
internal partial class PlayerList(Hud hud) : PanelContainer
{
    private const double RefreshSeconds = 0.5;
    private readonly GridContainer _grid = new() { Columns = 5, MouseFilter = MouseFilterEnum.Ignore };
    private double _untilRefresh;

    public override void _Ready()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        _grid.AddThemeConstantOverride("h_separation", 28);
        _grid.AddThemeConstantOverride("v_separation", 10);
        AddChild(_grid);
        VisibilityChanged += () => _untilRefresh = 0;
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }
        _untilRefresh -= delta;
        if (_untilRefresh <= 0)
        {
            _untilRefresh = RefreshSeconds;
            Refresh();
        }
    }

    private void Refresh()
    {
        HudStyle.Clear(_grid);
        foreach (string column in new[] { "player", "faction", "team", "status", "ping" })
        {
            _grid.AddChild(HudStyle.Label(Loc.T($"hud.players.{column}"), 16, HudStyle.Muted));
        }
        foreach (Player player in hud.World.Players)
        {
            if (!player.IsActive)
            {
                continue;
            }
            var name = new HBoxContainer { CustomMinimumSize = new Vector2(240, 0) };
            name.AddChild(HudStyle.PlayerChip(player.Color));
            name.AddChild(HudStyle.Label(hud.NameOf(player), 20, player.Seat == hud.Session.LocalSeat ? HudStyle.Accent : null));
            _grid.AddChild(name);
            _grid.AddChild(HudStyle.Label(Loc.T($"faction.{player.Faction.Id}.name")));
            _grid.AddChild(HudStyle.Label($"{player.Team + 1}"));
            _grid.AddChild(Status(player));
            _grid.AddChild(Ping(player));
        }
    }

    private HBoxContainer Status(Player player)
    {
        bool missing = hud.Session.MissingSeats.Contains(player.Seat);
        (string icon, string text) = player switch
        {
            { Eliminated: true } => ("eliminated", "hud.status.eliminated"),
            _ when missing => ("disconnected", "hud.status.disconnected"),
            { Controller: Controller.AiEasy } => ("computer", "hud.status.ai_easy"),
            { Controller: Controller.AiNormal } => ("computer", "hud.status.ai_normal"),
            { Controller: Controller.AiHard } => ("computer", "hud.status.ai_hard"),
            _ => ("human", "hud.status.playing"),
        };
        return IconAndText(icon, Loc.T(text));
    }

    private Control Ping(Player player)
    {
        int ping = player.IsAi || player.Seat == hud.Session.LocalSeat ? -1 : hud.Session.PingOf(player.Seat);
        return ping < 0
            ? HudStyle.Label("–", 18, HudStyle.Muted)
            : IconAndText(ping < 80 ? "latency_good" : ping < 200 ? "latency_fair" : "latency_poor", Loc.T("hud.players.ms", ping));
    }

    private static HBoxContainer IconAndText(string icon, string text)
    {
        var row = new HBoxContainer();
        row.AddChild(HudStyle.Picture(HudStyle.Icon(icon), 22));
        row.AddChild(HudStyle.Label(text));
        return row;
    }
}
