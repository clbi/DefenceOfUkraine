using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>Chat lines and the field to write in.</summary>
internal partial class ChatPanel(Hud hud) : VBoxContainer
{
    private const int MaxLength = 200;

    private readonly MessageFeed _feed = new(8, 12);
    private readonly HBoxContainer _entry = new() { Visible = false };
    private readonly Label _scope = HudStyle.Label(size: 18, color: HudStyle.Accent);
    private readonly LineEdit _input = new()
    {
        MaxLength = MaxLength,
        CustomMinimumSize = new Vector2(480, 40),
        ContextMenuEnabled = false,
    };
    private bool _teamOnly;

    public bool IsOpen => _entry.Visible;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_feed);
        _scope.AddThemeStyleboxOverride("normal", HudStyle.Box(HudStyle.Panel, margin: 8));
        _entry.AddChild(_scope);
        _entry.AddChild(_input);
        AddChild(_entry);
        _input.PlaceholderText = Loc.T("hud.chat.placeholder");
        _input.TextSubmitted += Send;
        _input.GuiInput += input =>
        {
            if (input is InputEventKey { Pressed: true, Keycode: Key.Escape })
            {
                _input.AcceptEvent();
                Close();
            }
        };
        _input.FocusExited += Close;
    }

    public void Open(bool teamOnly)
    {
        _teamOnly = teamOnly;
        _scope.Text = Loc.T(teamOnly ? "hud.chat.team" : "hud.chat.all");
        _entry.Visible = _feed.KeepAll = true;
        _input.Clear();
        _input.GrabFocus();
        _input.Edit();
    }

    public void Show(ChatMessage message)
    {
        Player sender = hud.World.Players[message.Seat];
        string name = message.TeamOnly ? Loc.T("hud.chat.from_team", Hud.NameOf(sender)) : Loc.T("hud.chat.from", Hud.NameOf(sender));
        _feed.Add(message.Text, HudStyle.Text, playerColor: sender.Color, sender: name);
        hud.Match.Play("ui_chat");
    }

    private void Send(string text)
    {
        text = text.Trim();
        if (text.Length > 0)
        {
            hud.Session.SendChat(text, _teamOnly);
        }
        Close();
    }

    private void Close()
    {
        if (!_entry.Visible)
        {
            return;
        }
        _entry.Visible = _feed.KeepAll = false;
        _input.ReleaseFocus();
    }
}
