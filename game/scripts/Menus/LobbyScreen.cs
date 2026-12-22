using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Audio;
using Sandbreaker.Net;

namespace Sandbreaker.Game.Menus;

/// <summary>The room before a network match, for the host and for those who join.</summary>
public partial class LobbyScreen : MenuScreen
{
    private const int MaxChatLength = 200;

    private LobbySetup _setup = null!;
    private MatchSetupView? _view;
    private RichTextLabel _chat = null!;
    private Label _status = null!;
    private Button _ready = null!;
    private int _humans = 1;
    private int _countdownShown = -1;

    public required Lobby Lobby { get; init; }

    protected override string Title => Loc.T("menu.lobby.title");
    protected override string Music => "music_war_table";
    protected override string BackText => Loc.T("menu.lobby.leave");

    private bool IsReady => Lobby.LocalSeat >= 0 && Lobby.State.Seats[Lobby.LocalSeat].Ready;

    protected override void Build()
    {
        _setup = new LobbySetup(Lobby, App.App.Instance.Content);
        _setup.MapRefused += () => AddSystemLine(Loc.T("menu.lobby.map_refused"));
        _status = MenuUi.Label(Loc.T("menu.lobby.connecting"));
        Footer.Add(_status);
        _ready = Footer.Add(MenuUi.Button(Loc.T("menu.lobby.ready"), ToggleReady, primary: true, sound: "ui_ready"));
        _ready.Disabled = true;

        Lobby.Changed += OnChanged;
        Lobby.ChatReceived += OnChat;
        Lobby.Closed += OnClosed;
        Lobby.MatchStarted += OnMatchStarted;
        if (Lobby.IsHost)
        {
            OnChanged();
        }
    }

    public override void _Process(double delta)
    {
        Lobby.Update(delta);
        ShowCountdown();
    }

    public override void _ExitTree()
    {
        Lobby.Changed -= OnChanged;
        Lobby.ChatReceived -= OnChat;
        Lobby.Closed -= OnClosed;
        Lobby.MatchStarted -= OnMatchStarted;
        Lobby.Leave();
    }

    protected override void GoBack() => App.App.Instance.Show(new MultiplayerScreen());

    private void OnChanged()
    {
        if (Lobby.LocalSeat < 0)
        {
            return;
        }
        if (_view is null)
        {
            // The view needs a map, which a client does not know until the host has answered.
            _view = new MatchSetupView { Setup = _setup, SeatStatus = DescribeSeat };
            BuildChat(_view.BelowSeats);
            Body.Add(_view.Tall());
            RememberTicket();
        }
        int humans = Enumerable.Range(0, Lobby.State.Seats.Length).Count(Lobby.State.IsHuman);
        if (humans != _humans)
        {
            GameAudio.Instance.Play(humans > _humans ? "ui_player_joined" : "ui_player_left");
            _humans = humans;
        }
        _ready.Disabled = false;
        _ready.Text = Loc.T(IsReady ? "menu.lobby.not_ready" : "menu.lobby.ready");
        ShowCountdown();
    }

    private void ShowCountdown()
    {
        if (Lobby.LocalSeat < 0)
        {
            return;
        }
        int seconds = Lobby.CountdownSeconds is { } left ? (int)Math.Ceiling(left) : -1;
        if (seconds != _countdownShown && seconds > 0)
        {
            GameAudio.Instance.Play("ui_countdown");
        }
        _countdownShown = seconds;
        _status.Text = seconds >= 0 ? Loc.T("menu.lobby.starting", seconds) : Lobby.StartProblem switch
        {
            StartProblem.NeedTwoPlayers => Loc.T("menu.lobby.need_players"),
            StartProblem.TeamTooLarge => Loc.T("menu.lobby.team_too_large"),
            StartProblem.NeedTwoTeams => Loc.T("menu.lobby.need_teams"),
            _ => Loc.T(IsReady ? "menu.lobby.waiting" : "menu.lobby.press_ready"),
        };
    }

    private (string Text, Color Color) DescribeSeat(int seat)
    {
        LobbySeat state = Lobby.State.Seats[seat];
        if (!Lobby.State.IsHuman(seat))
        {
            return ("", Colors.White);
        }
        string ping = !state.IsHost && state.Ping >= 0 ? Loc.T("menu.lobby.ping", state.Ping) + "  " : "";
        return state.Ready
            ? (ping + Loc.T("menu.lobby.is_ready"), MenuTheme.Good)
            : (ping + Loc.T("menu.lobby.is_not_ready"), MenuTheme.Muted);
    }

    private void BuildChat(VBoxContainer parent)
    {
        var panel = parent.Add(new PanelContainer().Wide().Tall()).Add(new VBoxContainer());
        panel.Add(MenuUi.Label(Loc.T("menu.lobby.chat"), MenuTheme.HeadingLabel));
        // Text from other players is only ever added as plain text, never as markup.
        _chat = panel.Add(new RichTextLabel { ScrollFollowing = true, FocusMode = FocusModeEnum.None }.Tall());
        var input = panel.Add(new LineEdit
        {
            PlaceholderText = Loc.T("menu.lobby.chat_hint"),
            MaxLength = MaxChatLength,
            KeepEditingOnTextSubmit = true,
        });
        input.TextSubmitted += text =>
        {
            if (text.Trim().Length > 0)
            {
                Lobby.SendChat(text);
            }
            input.Clear();
        };
        if (Lobby.IsHost)
        {
            AddSystemLine(DescribeAddress());
        }
    }

    private void OnChat(LobbyChat message)
    {
        GameAudio.Instance.Play("ui_chat");
        AddChatLine(message.Name + ": ", MenuTheme.Accent, message.Text);
    }

    private void AddSystemLine(string text) => AddChatLine(text, MenuTheme.Muted, "");

    private void AddChatLine(string start, Color startColor, string rest)
    {
        if (_chat.GetParagraphCount() > 1 || _chat.GetTotalCharacterCount() > 0)
        {
            _chat.Newline();
        }
        _chat.PushColor(startColor);
        _chat.AddText(start);
        _chat.Pop();
        _chat.AddText(rest);
    }

    /// <summary>Tells the host which address the others should type.</summary>
    private static string DescribeAddress()
    {
        string[] addresses = IP.GetLocalAddresses()
            .Where(address => address.Contains('.') && !address.StartsWith("127.") && !address.StartsWith("169.254."))
            .Distinct().ToArray();
        return addresses.Length == 0
            ? Loc.T("menu.lobby.no_address")
            : Loc.T("menu.lobby.address", string.Join(Loc.T("menu.lobby.address_or"), addresses));
    }

    private void ToggleReady() => Lobby.SetReady(!IsReady);

    private void RememberTicket()
    {
        if (Lobby is ClientLobby client)
        {
            Settings.Current.LastTicket = client.Ticket;
            Settings.Current.Save();
        }
    }

    private void OnClosed(NetError error) =>
        App.App.Instance.Show(new MultiplayerScreen { Message = Loc.T(ErrorKey(error)) });

    private void OnMatchStarted(IMatchSession session)
    {
        RememberTicket();
        GameAudio.Instance.Play("ui_match_start");
        App.App.Instance.StartMatch(session);
    }

    private static string ErrorKey(NetError error) => error switch
    {
        NetError.VersionMismatch => "menu.error.version",
        NetError.OtherGame => "menu.error.other_game",
        NetError.BalanceMismatch => "menu.error.balance",
        NetError.MapMismatch => "menu.error.map",
        NetError.LobbyFull => "menu.error.full",
        NetError.MatchInProgress => "menu.error.in_progress",
        NetError.Kicked => "menu.error.kicked",
        NetError.HostLeft => "menu.error.host_left",
        NetError.ConnectionFailed => "menu.error.no_answer",
        NetError.ConnectionLost => "menu.error.lost",
        _ => "menu.error.protocol",
    };
}
