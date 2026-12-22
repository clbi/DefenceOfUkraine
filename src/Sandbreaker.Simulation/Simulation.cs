using Sandbreaker.Simulation.Ai;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.Scenario;
using Sandbreaker.Simulation.State;
using Sandbreaker.Simulation.Systems;

namespace Sandbreaker.Simulation;

/// <summary>
/// One match. Give the same data, map, settings and commands to two instances and they stay
/// identical, step for step. No clock, no threads, no floating point.
/// </summary>
public sealed partial class Simulation
{
    private readonly List<GameCommand> _aiCommands = [];
    private readonly PlayerView[] _views;

    public GameData Data { get; }
    public MapData Map { get; }
    public MatchSettings Settings { get; }

    /// <summary>The campaign mission being played, or null in a skirmish.</summary>
    public Mission? Mission { get; }
    public World World { get; } = new();

    /// <summary>What happened during the last <see cref="Step"/>.</summary>
    public List<SimEvent> Events { get; } = [];

    internal MovementSystem Movement { get; }
    internal ProductionSystem Production { get; }
    internal EconomySystem Economy { get; }
    internal CombatSystem Combat { get; }
    internal AirliftSystem Airlift { get; }
    internal VisionSystem Vision { get; }
    internal BeastSystem Beasts { get; }
    internal TrenchSystem Trenches { get; }
    internal CommandSystem Commands { get; }
    internal ReinforcementSystem Reinforcements { get; }
    internal RulesSystem MatchRules { get; }

    /// <param name="mission">The mission that <see cref="MatchSettings.MissionId"/> names, or null in a skirmish.</param>
    public Simulation(GameData data, MapData map, MatchSettings settings, Mission? mission = null)
    {
        if ((mission?.Key ?? "") != settings.MissionId)
        {
            throw new InvalidDataException($"The match needs mission '{settings.MissionId}'.");
        }
        Mission = mission;
        Data = data;
        Map = map;
        Settings = settings;
        Movement = new MovementSystem(this);
        Production = new ProductionSystem(this);
        Economy = new EconomySystem(this);
        Combat = new CombatSystem(this);
        Airlift = new AirliftSystem(this);
        Vision = new VisionSystem(this);
        Beasts = new BeastSystem(this);
        Trenches = new TrenchSystem(this);
        Commands = new CommandSystem(this);
        Reinforcements = new ReinforcementSystem(this);
        MatchRules = new RulesSystem(this);
        MatchSetup.Build(this);
        _views = [.. World.Players.Select(player => new PlayerView(this, player.Seat))];
        Movement.Rebuild();
        Vision.UpdateAll();
        Economy.UpdateTotals();
    }

    public PlayerView View(int seat) => _views[seat];

    /// <summary>
    /// Runs one step. While the match is paused the commands are still handled, but time stands still.
    /// </summary>
    public void Step(IReadOnlyList<GameCommand> commands)
    {
        Events.Clear();
        foreach (GameCommand command in commands)
        {
            Commands.Execute(command);
        }
        if (World.PausedBy >= 0 || World.Finished)
        {
            return;
        }

        World.Tick++;
        RunAi();
        Economy.Update();
        Production.Update();
        Reinforcements.Update();
        Trenches.Update();
        Movement.Update();
        Combat.Update();
        Airlift.Update();
        Beasts.Update();
        RemoveDead();
        Economy.UpdateTotals();
        Vision.Update();
        MatchRules.Update();
        // An eliminated player's last units go at once, also when this was the final step.
        RemoveDead();
    }

    private void RunAi()
    {
        foreach (Player player in World.Players)
        {
            if (!player.IsAi || player.Eliminated || World.Scenario.IsPassive(player.Seat))
            {
                continue;
            }
            _aiCommands.Clear();
            AiController.Think(_views[player.Seat], player.Ai, _aiCommands);
            foreach (GameCommand command in _aiCommands)
            {
                command.Seat = player.Seat;
                Commands.Execute(command);
            }
        }
    }

    public ulong Checksum()
    {
        var hasher = new StateHasher();
        World.Sync(hasher, Data);
        return hasher.Hash;
    }

    /// <summary>Text dump of the whole state, for desync logs.</summary>
    public string Dump()
    {
        var dumper = new StateDumper();
        World.Sync(dumper, Data);
        return dumper.ToString();
    }

    public byte[] Save()
    {
        var writer = new StateWriter();
        World.Sync(writer, Data);
        return writer.ToArray();
    }

    /// <summary>Continues a match from <see cref="Save"/>. Data, map, settings and mission must be the original ones.</summary>
    public static Simulation Load(GameData data, MapData map, MatchSettings settings, byte[] saved, Mission? mission = null)
    {
        var simulation = new Simulation(data, map, settings, mission);
        simulation.World.Sync(new StateReader(saved), data);
        simulation.Movement.Rebuild();
        return simulation;
    }

    internal void Raise(SimEventType type, int seat, int entityId = 0, int typeIndex = 0, int x = 0, int y = 0, int x2 = 0, int y2 = 0) =>
        Events.Add(new SimEvent(type, seat, entityId, typeIndex, x, y, x2, y2));
}
