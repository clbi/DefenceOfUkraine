using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Net;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Menus;

/// <summary>Host a match, or join one from the list of the local network, with a room code or by address.</summary>
public partial class MultiplayerScreen : MenuScreen
{
    private readonly LanBrowser _browser = new(App.App.Instance.Context);
    private VBoxContainer _games = null!;
    private LineEdit _address = null!;
    private Label _message = null!;

    /// <summary>Why the player ended up here again, such as a lost connection.</summary>
    public string Message { get; init; } = "";

    protected override string Title => Loc.T("menu.multiplayer.title");

    protected override void Build()
    {
        HBoxContainer columns = Body.Add(new HBoxContainer().Tall());
        columns.AddThemeConstantOverride("separation", 28);

        VBoxContainer list = columns.PanelBox(Loc.T("menu.multiplayer.lan_games"), 1.6f);
        ScrollContainer scroll = list.Add(new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        }.Tall());
        _games = scroll.Add(new VBoxContainer().Wide());

        VBoxContainer right = columns.Add(new VBoxContainer().Wide());
        right.AddThemeConstantOverride("separation", 28);

        VBoxContainer player = right.PanelBox(Loc.T("menu.multiplayer.your_name"));
        LineEdit name = player.Add(new LineEdit { Text = Settings.Current.PlayerName, MaxLength = Settings.MaxNameLength });
        name.TextChanged += text => Settings.Current.PlayerName = text;

        VBoxContainer host = right.PanelBox(Loc.T("menu.multiplayer.host"));
        host.Add(MenuUi.Paragraph(Loc.T("menu.multiplayer.host_help")));
        host.Add(MenuUi.Button(Loc.T("menu.multiplayer.host_button"), Host, primary: true));

        VBoxContainer join = right.PanelBox(Loc.T("menu.multiplayer.join"));
        join.Add(MenuUi.Paragraph(Loc.T("menu.multiplayer.join_help")));
        HBoxContainer row = join.Add(new HBoxContainer());
        _address = row.Add(new LineEdit
        {
            Text = Settings.Current.LastAddress,
            PlaceholderText = Loc.T("menu.multiplayer.address_example"),
        }.Wide());
        _address.TextSubmitted += _ => JoinAddress();
        row.Add(MenuUi.Button(Loc.T("menu.multiplayer.join_button"), JoinAddress)).CustomMinimumSize = new Vector2(130, 48);

        _message = right.Add(MenuUi.Paragraph(Message, ""));
        _message.SelfModulate = MenuTheme.Bad;

        _browser.Changed += ShowGames;
        ShowGames();
    }

    public override void _Process(double delta) => _browser.Update(delta);

    public override void _ExitTree()
    {
        Settings.Current.Save();
        _browser.Dispose();
    }

    private void ShowGames()
    {
        _games.Clear();
        if (_browser.Games.Count == 0)
        {
            _games.Add(MenuUi.Paragraph(Loc.T("menu.multiplayer.searching")));
        }
        foreach (FoundGame found in _browser.Games)
        {
            HBoxContainer row = _games.Add(new PanelContainer { ThemeTypeVariation = MenuTheme.RowPanel }).Add(new HBoxContainer());
            VBoxContainer texts = row.Add(new VBoxContainer().Wide());
            texts.AddThemeConstantOverride("separation", 2);
            GameEdition? edition = GameEdition.Find(found.Game.Game);
            texts.Add(MenuUi.Label(edition is null || edition == App.App.Instance.Edition
                ? found.Game.HostName : $"{found.Game.HostName} - {edition.Name}"));
            string map = App.App.Instance.Context.FindMap(found.Game.MapId) is { } known
                ? MatchSetupView.MapName(known)
                : found.Game.MapId;
            texts.Add(MenuUi.Label(
                Loc.T("menu.multiplayer.game_info", map, found.Game.Players, found.Game.OpenSeats), MenuTheme.MutedLabel));
            string problem = !found.VersionMatches || edition is null ? "menu.multiplayer.other_version"
                : found.Game.OpenSeats == 0 ? "menu.multiplayer.full" : "";
            if (problem.Length > 0)
            {
                row.Add(MenuUi.Label(Loc.T(problem), MenuTheme.MutedLabel));
                continue;
            }
            row.Add(MenuUi.Button(Loc.T("menu.multiplayer.join_button"), () =>
            {
                App.App.Instance.ChooseGame(edition!);
                Join(found.Address, found.Port);
            }));
        }
    }

    private void Host()
    {
        Settings.Current.Save();
        if (ENetTransport.Host() is not { } transport)
        {
            _message.Text = Loc.T("menu.multiplayer.port_taken", ENetTransport.DefaultPort);
            return;
        }
        App.App app = App.App.Instance;
        MapData map = app.Content.Maps.FirstOrDefault(map => map.MaxPlayers == MatchSettings.SeatCount) ?? app.Content.Maps[0];
        var relay = new RelayHost(Settings.Current.RelayAddress());
        app.Show(new LobbyScreen
        {
            Relay = relay,
            Lobby = new HostLobby(
                app.Context, new CombinedHost(transport, relay), Settings.Current.PlayerName, map.Id,
                new LanAnnouncer(ENetTransport.DefaultPort)),
        });
    }

    /// <summary>Accepts a room code, or an IP address or computer name with or without a port after a colon.</summary>
    private void JoinAddress()
    {
        string text = _address.Text.Trim();
        if (RoomCode.TryParse(text, out string code))
        {
            Uri server = Settings.Current.RelayAddress();
            Join(code, () => new RelayGuest(server, code));
            return;
        }
        string address = text;
        int port = ENetTransport.DefaultPort;
        int colon = text.LastIndexOf(':');
        if (colon >= 0 && colon == text.IndexOf(':'))
        {
            address = text[..colon];
            if (!int.TryParse(text[(colon + 1)..], out port) || port is < 1 or > 65535)
            {
                address = "";
            }
        }
        if (address.Length == 0)
        {
            _message.Text = Loc.T("menu.multiplayer.bad_address");
            return;
        }
        Join(address, port);
    }

    private static void Join(string address, int port) => Join(
        port == ENetTransport.DefaultPort ? address : $"{address}:{port}", () => ENetTransport.Join(address, port));

    /// <param name="target">What the player can type to come back here.</param>
    /// <param name="otherGame">True on the second attempt, with the other game in the program.</param>
    private static void Join(string target, Func<ITransport> connect, bool otherGame = false)
    {
        Settings settings = Settings.Current;
        ulong ticket = target == settings.LastAddress ? settings.LastTicket : 0;
        settings.LastAddress = target;
        settings.LastTicket = ticket;
        settings.Save();
        App.App.Instance.Show(new LobbyScreen
        {
            Lobby = new ClientLobby(App.App.Instance.Context, connect, settings.PlayerName, ticket),
            // The code or address does not tell which game the host plays, so try the other one too.
            JoinOtherGame = otherGame ? null : () =>
            {
                App.App.Instance.ChooseGame(GameEdition.All.First(edition => edition != App.App.Instance.Edition));
                Join(target, connect, otherGame: true);
            },
        });
    }
}
