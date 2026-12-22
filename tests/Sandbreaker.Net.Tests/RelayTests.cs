using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Sandbreaker.Simulation.Commands;

namespace Sandbreaker.Net.Tests;

/// <summary>Runs against the real server, so it needs Go. Without Go the test is skipped.</summary>
internal sealed class RelayFactAttribute : FactAttribute
{
    public RelayFactAttribute()
    {
        if (!RelayServer.HasGo)
        {
            Skip = "Go is not installed.";
        }
    }
}

/// <summary>A relay server on this computer that can be stopped and started again.</summary>
public sealed class RelayServer : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("relay").FullName;
    private readonly int _port = FreePort();
    private Process? _process;

    public static bool HasGo { get; } = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
        .Any(folder => File.Exists(Path.Combine(folder, OperatingSystem.IsWindows() ? "go.exe" : "go")));

    public RelayServer()
    {
        if (!HasGo)
        {
            return;
        }
        using Process build = Process.Start(new ProcessStartInfo("go", ["build", "-o", Program, "."])
        {
            WorkingDirectory = Path.GetFullPath(Path.Combine(SourceDirectory(), "../../server")),
        })!;
        build.WaitForExit();
        Assert.Equal(0, build.ExitCode);
        Start();
    }

    /// <summary>The matches that the server has counted so far, as JSON.</summary>
    public string[] Matches => File.Exists(Path.Combine(_folder, "matches.jsonl"))
        ? File.ReadAllLines(Path.Combine(_folder, "matches.jsonl")) : [];

    public Uri Address => new($"ws://127.0.0.1:{_port}");
    private string Program => Path.Combine(_folder, OperatingSystem.IsWindows() ? "relay.exe" : "relay");

    public void Start()
    {
        var info = new ProcessStartInfo(Program) { RedirectStandardError = true };
        info.Environment["RELAY_LISTEN"] = $"127.0.0.1:{_port}";
        // The server only counts matches when it has an admin page.
        info.Environment["RELAY_ADMIN_PASSWORD"] = "only-for-testing";
        info.Environment["RELAY_DATA"] = _folder;
        _process = Process.Start(info)!;
        _process.ErrorDataReceived += (_, _) => { };
        _process.BeginErrorReadLine();
    }

    public void Stop()
    {
        _process?.Kill();
        _process?.WaitForExit();
        _process = null;
    }

    public void Dispose()
    {
        Stop();
        Directory.Delete(_folder, recursive: true);
    }

    internal static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static string SourceDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
}

public sealed class RelayTests(RelayServer server) : IClassFixture<RelayServer>
{
    /// <summary>Lobby and match time runs faster than the clock, so that the tests are short.</summary>
    private const double TimeFactor = 4;

    private readonly List<Computer> _computers = [];

    private sealed class Computer
    {
        public required Lobby Lobby { get; init; }
        public IMatchSession? Session;
        public NetError Error;
    }

    private void Run(Func<bool> until, double limit = 15)
    {
        long start = Stopwatch.GetTimestamp();
        long last = start;
        while (!until())
        {
            Assert.True(Stopwatch.GetElapsedTime(start).TotalSeconds < limit, "It took too long.");
            Thread.Sleep(5);
            double delta = Stopwatch.GetElapsedTime(last).TotalSeconds * TimeFactor;
            last = Stopwatch.GetTimestamp();
            foreach (Computer computer in _computers)
            {
                if (computer.Session is { } session)
                {
                    session.Update(delta);
                }
                else
                {
                    computer.Lobby.Update(delta);
                }
            }
        }
    }

    private Computer Add(Lobby lobby)
    {
        var computer = new Computer { Lobby = lobby };
        lobby.Closed += error => computer.Error = error;
        lobby.MatchStarted += session => computer.Session = session;
        _computers.Add(computer);
        return computer;
    }

    private RelayHost Host()
    {
        var relay = new RelayHost(server.Address);
        Add(new HostLobby(TestTable.Context(), new CombinedHost(new SimulatedNetwork().Listen(), relay), "Host", "big"));
        Run(() => relay.State == RelayState.Open);
        return relay;
    }

    private Computer Join(string code) =>
        Add(new ClientLobby(TestTable.Context(), () => new RelayGuest(server.Address, code), "Guest"));

    private void StartMatch()
    {
        Run(() => _computers.All(computer => computer.Lobby.LocalSeat >= 0));
        _computers.ForEach(computer => computer.Lobby.SetReady(true));
        Run(() => _computers.All(computer => computer.Session?.State == SessionState.Running));
    }

    private void Finish()
    {
        _computers.ForEach(computer =>
        {
            computer.Session?.Leave();
            computer.Lobby.Leave();
        });
    }

    private int Steps(int computer) => ((NetworkSession)_computers[computer].Session!).Record.StepCount;

    [RelayFact]
    public void FourPlayersPlayWithARoomCode()
    {
        RelayHost relay = Host();
        for (int i = 0; i < 3; i++)
        {
            Join(relay.Code.ToLowerInvariant().Insert(2, " ") is var typed && RoomCode.TryParse(typed, out string code) ? code : "");
        }
        StartMatch();
        _computers[2].Session!.Submit(GameCommand.Units(CommandType.Move, 0, [1], 7, 7));
        Run(() => Enumerable.Range(0, 4).All(i => Steps(i) > 200));
        Assert.All(_computers, computer =>
        {
            Assert.Equal(SessionState.Running, computer.Session!.State);
            Assert.Contains("Move 7,7", string.Join('\n', TestTable.CommandLog((NetworkSession)computer.Session, 200)));
            Assert.InRange(computer.Session.PingOf(1), 0, 200);
        });

        _computers[0].Session!.Leave();
        Run(() => _computers.Skip(1).All(computer => computer.Session!.State == SessionState.HostLost));
        Assert.All(_computers.Skip(1), computer => Assert.Equal(NetError.HostLeft, computer.Session!.CloseReason));
        Finish();
    }

    [RelayFact]
    public void TheMatchSurvivesARestartOfTheServer()
    {
        RelayHost relay = Host();
        string code = relay.Code;
        Join(code);
        Join(code);
        StartMatch();
        Run(() => Steps(0) > 40);
        server.Stop();
        Run(() => _computers.All(computer => computer.Session!.State == SessionState.WaitingForReconnect));
        int stopped = Steps(0);
        server.Start();
        Run(() => _computers.All(computer => computer.Session!.State == SessionState.Running), limit: 25);
        Assert.Equal(code, relay.Code);
        Run(() => Enumerable.Range(0, 3).All(i => Steps(i) > stopped + 60));
        Assert.All(_computers, computer => Assert.NotEqual(SessionState.Desynced, computer.Session!.State));

        // The new server has heard about the match too.
        int before = server.Matches.Length;
        _computers[0].Session!.Leave();
        Run(() => server.Matches.Length > before);
        Assert.Contains("\"end\":\"left\"", server.Matches[^1]);
        Finish();
    }

    [RelayFact]
    public void TheServerLearnsHowTheMatchWent()
    {
        int before = server.Matches.Length;
        Join(Host().Code);
        StartMatch();
        Run(() => Steps(0) > 100);
        _computers[1].Session!.Submit(new GameCommand { Type = CommandType.Surrender });
        Run(() => server.Matches.Length > before);
        Finish();

        JsonElement match = JsonDocument.Parse(Assert.Single(server.Matches[before..])).RootElement;
        Assert.Equal("sandbreaker", match.GetProperty("game").GetString());
        Assert.Equal("big", match.GetProperty("map").GetString());
        Assert.Equal("won", match.GetProperty("end").GetString());
        Assert.InRange(match.GetProperty("seconds").GetInt32(), 4, 60);
        Assert.Equal(2, match.GetProperty("countries").GetArrayLength());
        Assert.Equal([true, false], match.GetProperty("seats").EnumerateArray().Select(seat => seat.GetProperty("won").GetBoolean()));
        Assert.DoesNotContain("Guest", match.GetRawText());
    }

    [RelayFact]
    public void AWrongCodeIsExplained()
    {
        Computer guest = Join("XXXXX");
        Run(() => guest.Error != NetError.None);
        Assert.Equal(NetError.RoomNotFound, guest.Error);
    }

    [Fact]
    public void AMissingServerDoesNotStopTheLocalNetwork()
    {
        var nobody = new Uri("ws://127.0.0.1:9");
        var network = new SimulatedNetwork();
        var relay = new RelayHost(nobody);
        Add(new HostLobby(TestTable.Context(), new CombinedHost(network.Listen(), relay), "Host", "big"));
        Computer online = Add(new ClientLobby(TestTable.Context(), () => new RelayGuest(nobody, "BBBBB"), "Online"));
        Computer local = Add(new ClientLobby(TestTable.Context(), network.Connect, "Local"));
        Run(() =>
        {
            network.Advance(0.01);
            return local.Lobby.LocalSeat == 1 && relay.State == RelayState.Unavailable && online.Error != NetError.None;
        });
        Assert.Equal(NetError.RelayUnavailable, online.Error);
        Finish();
    }

    [Fact]
    public async Task ARoomClosedByTheAdminIsNotTakenBack()
    {
        // Only a passkey can close a room on the real server, so this stands in for it.
        int port = RelayServer.FreePort();
        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        int calls = 0;
        Task answering = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                WebSocket socket = (await (await listener.GetContextAsync()).AcceptWebSocketAsync(null)).WebSocket;
                calls++;
                await socket.SendAsync("KX7PM a-secret-of-the-room"u8.ToArray(), WebSocketMessageType.Binary, true, default);
                await socket.CloseOutputAsync((WebSocketCloseStatus)RelayProtocol.ClosedByAdmin, "", default);
            }
        });
        using var relay = new RelayHost(new Uri($"ws://127.0.0.1:{port}"));
        long started = Stopwatch.GetTimestamp();
        while (relay.State != RelayState.Closed)
        {
            Assert.True(Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(10), $"still {relay.State}");
            relay.Poll();
            await Task.Delay(5);
        }
        // Longer than the first retry after an ordinary loss.
        for (started = Stopwatch.GetTimestamp(); Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(1.5);)
        {
            relay.Poll();
            await Task.Delay(20);
        }
        Assert.Equal(RelayState.Closed, relay.State);
        Assert.Equal(1, calls);
        listener.Stop();
        await Assert.ThrowsAnyAsync<Exception>(() => answering);
    }

    [Theory]
    [InlineData("kx7pm", true)]
    [InlineData(" KX7-PM ", true)]
    [InlineData("192.168.1.20", false)]
    [InlineData("KX7P", false)]
    [InlineData("CLAES", false)]
    [InlineData("", false)]
    public void CodesAreToldFromAddresses(string text, bool isCode) => Assert.Equal(isCode, RoomCode.TryParse(text, out _));
}
