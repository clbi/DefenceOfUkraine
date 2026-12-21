using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>Tells why time stands still: a pause, a lost connection or a slow computer.</summary>
internal partial class StatusBanner(Hud hud) : PanelContainer
{
    /// <summary>Short waits happen all the time and are not worth a message.</summary>
    private const double WaitBeforeShowing = 0.7;

    private readonly TextureRect _icon = HudStyle.Picture(null, 36);
    private readonly Label _title = HudStyle.Label(size: 26, color: HudStyle.Accent);
    private readonly Label _detail = HudStyle.Label(size: 18);
    private Button _resume = null!;
    private double _waited;

    public override void _Ready()
    {
        Visible = false;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        AddChild(row);
        row.AddChild(_icon);
        var texts = new VBoxContainer();
        texts.AddChild(_title);
        texts.AddChild(_detail);
        row.AddChild(texts);
        _resume = HudStyle.Button(hud, Loc.T("hud.pause.resume"), hud.TogglePause, "play");
        _resume.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(_resume);
    }

    public override void _Process(double delta)
    {
        SessionState state = hud.Session.State;
        _waited = state == SessionState.WaitingForPlayers ? _waited + delta : 0;
        _resume.Visible = state == SessionState.Paused && hud.CanResume;
        switch (state)
        {
            case SessionState.Paused:
                Player? pausedBy = hud.World.PausedBy is >= 0 and < MatchSettings.SeatCount ? hud.World.Players[hud.World.PausedBy] : null;
                Set("pause", Loc.T("hud.pause.title"), pausedBy is null
                    ? ""
                    : hud.IsOnlyHuman ? "" : Loc.T("hud.pause.by", hud.NameOf(pausedBy), pausedBy.PausesLeft));
                break;
            case SessionState.WaitingForReconnect:
                // The seats include our own when this is the computer that lost the connection.
                bool self = hud.Session.MissingSeats.Contains(hud.Session.LocalSeat);
                double seconds = Math.Ceiling(hud.Session.ReconnectSecondsLeft);
                Set("disconnected",
                    self ? Loc.T("hud.reconnect.self") : Loc.T("hud.reconnect.title", Missing()),
                    Loc.T(self ? "hud.reconnect.self_detail" : "hud.reconnect.detail", seconds));
                break;
            case SessionState.WaitingForPlayers when _waited > WaitBeforeShowing:
                Set("waiting", Loc.T("hud.waiting.title"), Missing());
                break;
            default:
                Visible = false;
                break;
        }
    }

    private void Set(string icon, string title, string detail)
    {
        _icon.Texture = HudStyle.Icon(icon);
        _title.Text = title;
        _detail.Text = detail;
        _detail.Visible = detail.Length > 0;
        Visible = true;
        ResetSize();
    }

    private string Missing()
    {
        IReadOnlyList<int> seats = hud.Session.MissingSeats;
        return seats.Count == 0
            ? Loc.T("hud.waiting.someone")
            : string.Join(", ", seats.Select(seat => hud.NameOf(hud.World.Players[seat])));
    }
}
