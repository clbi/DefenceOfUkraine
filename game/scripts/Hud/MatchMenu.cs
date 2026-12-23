using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Commands;

namespace Sandbreaker.Game.Hud;

/// <summary>The menu behind Esc, and the message when the match cannot go on.</summary>
internal partial class MatchMenu(Hud hud) : ColorRect
{
    private readonly Label _title = HudStyle.Label(size: 32, color: HudStyle.Accent);
    private readonly Label _detail = HudStyle.Label(size: 18);
    private readonly VBoxContainer _buttons = new();
    private bool _broken;

    public override void _Ready()
    {
        Visible = false;
        Color = new Color(0, 0, 0, 0.55f);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(420, 0) };
        center.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 14);
        panel.AddChild(column);
        _title.HorizontalAlignment = _detail.HorizontalAlignment = HorizontalAlignment.Center;
        _detail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(_title);
        column.AddChild(_detail);
        _buttons.AddThemeConstantOverride("separation", 8);
        column.AddChild(_buttons);
    }

    public override void _Process(double delta)
    {
        if (!_broken && hud.Session.State is SessionState.Desynced or SessionState.HostLost)
        {
            _broken = true;
            ShowBroken(hud.Session.State);
        }
    }

    /// <summary>Closes the menu if it is open, unless it is the message that the match is over.</summary>
    public void Toggle()
    {
        if (_broken)
        {
            return;
        }
        if (Visible)
        {
            Visible = false;
            return;
        }
        Show(Loc.T("hud.menu.title"), "");
        Add("hud.menu.continue", () => Visible = false);
        Add("hud.menu.guide", () =>
        {
            Visible = false;
            hud.ShowGuide();
        });
        if (hud.CanCommand)
        {
            int left = hud.World.Players[hud.Session.LocalSeat].PausesLeft;
            bool paused = hud.World.PausedBy >= 0;
            Button pause = Add(paused ? "hud.pause.resume" : hud.IsOnlyHuman ? "hud.menu.pause_free" : "hud.menu.pause", () =>
            {
                Visible = false;
                hud.TogglePause();
            }, left);
            pause.Disabled = paused ? !hud.CanResume : left <= 0 && !hud.IsOnlyHuman;
            Add("hud.menu.surrender", () => Confirm("surrender", () =>
            {
                Visible = false;
                hud.Submit(GameCommand.Simple(CommandType.Surrender, hud.Session.LocalSeat));
            }));
        }
        Add("hud.menu.leave", () =>
        {
            if (hud.CanCommand)
            {
                Confirm("leave", hud.Leave, hud.Sim.Mission is null ? null : Loc.T("hud.confirm.leave.mission"));
            }
            else
            {
                hud.Leave();
            }
        });
    }

    private void Confirm(string id, Action action, string? detail = null)
    {
        Show(Loc.T($"hud.confirm.{id}.title"), detail ?? Loc.T($"hud.confirm.{id}.detail"));
        Add($"hud.confirm.{id}.yes", action);
        Add("hud.confirm.no", () => Visible = false);
    }

    private void ShowBroken(SessionState state)
    {
        bool desynced = state == SessionState.Desynced;
        string reason = desynced ? "hud.desync" : hud.Session.CloseReason switch
        {
            NetError.HostLeft => "hud.host_lost",
            NetError.MatchInProgress => "hud.seat_taken",
            _ => "hud.connection_lost",
        };
        string detail = Loc.T($"{reason}.detail");
        if (desynced && hud.Session.DesyncLogPath is string log)
        {
            detail += "\n\n" + Loc.T("hud.desync.log", ProjectSettings.GlobalizePath($"user://{log}"));
        }
        Show(Loc.T($"{reason}.title"), detail);
        Add("hud.menu.statistics", () =>
        {
            Visible = false;
            hud.ShowResults();
        });
        Add("hud.menu.leave", hud.Leave);
    }

    private void Show(string title, string detail)
    {
        _title.Text = title;
        _detail.Text = detail;
        _detail.Visible = detail.Length > 0;
        HudStyle.Clear(_buttons);
        Visible = true;
    }

    private Button Add(string key, Action pressed, params object[] args)
    {
        Button button = HudStyle.Button(hud, Loc.T(key, args), pressed);
        button.CustomMinimumSize = new Vector2(0, 46);
        _buttons.AddChild(button);
        return button;
    }
}
