using System.Runtime.CompilerServices;
using System.Text.Json;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Net.Tests;

/// <summary>A host and its friends around one simulated network, driven at 60 frames per second.</summary>
internal sealed class TestTable
{
    private const double FrameTime = 1.0 / 60;

    public static GameData Data { get; } = GameData.LoadFromDirectory(
        Path.GetFullPath(Path.Combine(SourceDirectory(), "../../game/data/balance")));

    /// <summary>The second game, where the faction decides the side.</summary>
    public static GameData UkraineData { get; } = GameData.LoadFromDirectory(
        Path.GetFullPath(Path.Combine(SourceDirectory(), "../../game/data/ukraine/balance")));

    public static MapData BigMap { get; } = FlatMap("big", 4);
    public static MapData SmallMap { get; } = FlatMap("small", 2);

    public SimulatedNetwork Network { get; } = new();
    public List<Seat> Seats { get; } = [];

    /// <summary>Steps between the checksums that the test keeps.</summary>
    public int ChecksumInterval { get; set; } = 1;
    public HostLobby HostLobby => (HostLobby)Seats[0].Lobby;
    public HostSession Host => (HostSession)Seats[0].Session!;

    /// <summary>One computer.</summary>
    internal sealed class Seat
    {
        public required Lobby Lobby { get; init; }
        public required Dictionary<string, byte[]> Files { get; init; }
        public IMatchSession? Session { get; set; }
        public NetError Error { get; set; }
        public List<string> Chat { get; } = [];
        public List<ulong> Checksums { get; } = [];
        public List<GameCommand> Commands { get; } = [];
        public SimulatedNetwork.ClientTransport? Transport { get; set; }
        /// <summary>A frozen computer does not run at all.</summary>
        public bool Frozen { get; set; }
        public NetworkSession Net => (NetworkSession)Session!;
    }

    public static MapData RealMap(string id) => MapData.Parse(File.ReadAllText(
        Path.GetFullPath(Path.Combine(SourceDirectory(), $"../../game/data/maps/{id}.json"))));

    private static string SourceDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    public static MapData FlatMap(string id, int players, int size = 40, char ground = '#') => MapData.Parse(JsonSerializer.Serialize(new
    {
        formatVersion = 1, id, nameKey = "", descriptionKey = "", width = size, height = size, maxPlayers = players,
        terrain = Enumerable.Repeat(new string(ground, size), size),
        startPositions = new[] { new { x = 6, y = 6 }, new { x = size - 7, y = size - 7 }, new { x = size - 7, y = 6 }, new { x = 6, y = size - 7 } }.Take(players),
        mawSpawns = new[] { new { x = size / 2, y = size / 2 } },
    }));

    public static GameContext Context(Dictionary<string, byte[]>? files = null, string version = "1.0", params MapData[] maps) =>
        new(version, Data, maps.Length > 0 ? maps : [BigMap, SmallMap], (path, content) => (files ?? [])[path] = content);

    public static GameContext UkraineContext(Dictionary<string, byte[]>? files = null, params MapData[] maps) =>
        new("1.0", UkraineData, maps.Length > 0 ? maps : [BigMap, SmallMap], (path, content) => (files ?? [])[path] = content) { Game = "ukraine" };

    public static TestTable WithPlayers(int count, bool ukraine = false)
    {
        var table = new TestTable();
        table.AddHost(context: ukraine ? UkraineContext() : null);
        for (int i = 1; i < count; i++)
        {
            table.Join($"Player{i}", ukraine ? UkraineContext() : null);
            table.Run(0.2 + table.Network.Delay * 4);
        }
        return table;
    }

    /// <summary>A match that has just started, with humans only.</summary>
    public static TestTable InMatch(int players, Action<TestTable>? prepare = null, bool ukraine = false)
    {
        TestTable table = WithPlayers(players, ukraine);
        prepare?.Invoke(table);
        table.StartMatch();
        return table;
    }

    public void StartMatch()
    {
        Run(1);
        foreach (Seat seat in Seats)
        {
            seat.Lobby.SetReady(true);
        }
        Run(5);
        Assert.All(Seats, seat => Assert.NotNull(seat.Session));
    }

    public void AddHost(MapData? map = null, GameContext? context = null)
    {
        var files = new Dictionary<string, byte[]>();
        map ??= BigMap;
        Add(new HostLobby(context ?? Context(files, maps: [map, SmallMap]), Network.Listen(), "Host", map.Id), files);
    }

    public Seat Join(string name, GameContext? context = null, ulong ticket = 0, params MapData[] maps)
    {
        var files = new Dictionary<string, byte[]>();
        Seat? seat = null;
        SimulatedNetwork.ClientTransport? first = null;
        var lobby = new ClientLobby(context ?? Context(files, maps: maps), () =>
        {
            SimulatedNetwork.ClientTransport transport = Network.Connect();
            first ??= transport;
            if (seat is not null)
            {
                seat.Transport = transport;
            }
            return transport;
        }, name, ticket);
        seat = Add(lobby, files);
        seat.Transport = first;
        return seat;
    }

    private Seat Add(Lobby lobby, Dictionary<string, byte[]> files)
    {
        var seat = new Seat { Lobby = lobby, Files = files };
        lobby.Closed += error => seat.Error = error;
        lobby.ChatReceived += chat => seat.Chat.Add($"{chat.Name}: {chat.Text}");
        lobby.MatchStarted += session =>
        {
            seat.Session = session;
            session.ChatReceived += chat => seat.Chat.Add($"{chat.Seat}: {chat.Text}");
            int steps = 0;
            session.Stepped += () =>
            {
                if (steps++ % ChecksumInterval == 0)
                {
                    seat.Checksums.Add(session.Simulation.Checksum());
                }
            };
        };
        Seats.Add(seat);
        return seat;
    }

    /// <summary>Lets time pass on all computers.</summary>
    public void Run(double seconds, Action? everyFrame = null)
    {
        for (int i = 0; i < seconds / FrameTime; i++)
        {
            Network.Advance(FrameTime);
            everyFrame?.Invoke();
            foreach (Seat seat in Seats.Where(seat => !seat.Frozen))
            {
                if (seat.Session is { } session)
                {
                    session.Update(FrameTime);
                }
                else
                {
                    seat.Lobby.Update(FrameTime);
                }
            }
        }
    }

    /// <summary>Every computer has been through the same states, as far as each has come.</summary>
    public void AssertInSync(int atLeastSteps)
    {
        Assert.All(Seats, seat =>
        {
            int common = Math.Min(seat.Checksums.Count, Seats[0].Checksums.Count);
            Assert.True(common >= atLeastSteps, $"Only {common} steps.");
            Assert.Equal(Seats[0].Checksums.Take(common), seat.Checksums.Take(common));
            Assert.NotEqual(SessionState.Desynced, seat.Session!.State);
        });
    }

    public static List<string> CommandLog(NetworkSession session, int uptoStep) =>
        [.. session.Record.Frames.Where(frame => frame.Step < uptoStep)
            .SelectMany(frame => frame.Commands.Select(command => $"{frame.Step} {command.Seat} {command.Type} {command.X},{command.Y}"))];
}
