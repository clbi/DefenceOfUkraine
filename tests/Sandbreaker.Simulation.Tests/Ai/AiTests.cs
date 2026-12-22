using Sandbreaker.Simulation.Ai;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests.Ai;

/// <summary>
/// Single decisions in hand-made situations. Seat 0 is the computer opponent, with its base at the
/// top left. The enemy at seat 1 starts at the bottom right.
/// </summary>
public class AiTests
{
    private const int LateTick = 20000;

    public static TheoryData<Controller> Levels => [Controller.AiEasy, Controller.AiNormal, Controller.AiHard];

    private static Simulation Create(Controller level, int players = 2, int[]? teams = null, bool explored = true)
    {
        MatchSettings settings = TestWorld.Settings(players);
        settings.Seats[0].Controller = level;
        for (int seat = 0; seat < (teams?.Length ?? 0); seat++)
        {
            settings.Seats[seat].Team = teams![seat];
        }
        // Rock with sand and crystal in the middle.
        MapData map = TestWorld.FlatMap(64, '#', rows =>
        {
            for (int y = 24; y < 40; y++)
            {
                for (int x = 24; x < 40; x++)
                {
                    rows[y][x] = x is > 28 and < 35 && y is > 28 and < 35 ? 'c' : '.';
                }
            }
        });
        Simulation sim = TestWorld.Create(map, settings);
        sim.World.Units.Clear();
        sim.Movement.Rebuild();
        Array.Fill(sim.World.Players[0].Vision, explored ? Player.Explored : Player.Unexplored);
        return sim;
    }

    private static Building Build(Simulation sim, int seat, string id, int x, int y) => sim.Building(seat, id, x, y);

    private static Unit Spawn(Simulation sim, int seat, string id, int x, int y) =>
        sim.SpawnUnit(seat, sim.Data.Unit(id), sim.World.CellOf(x, y))!;

    private static List<Unit> SpawnMany(Simulation sim, int seat, string id, int count, int x, int y) =>
        [.. Enumerable.Range(0, count).Select(_ => Spawn(sim, seat, id, x, y))];

    private static void Reveal(Simulation sim, int left, int top, int size)
    {
        for (int y = top; y < top + size; y++)
        {
            for (int x = left; x < left + size; x++)
            {
                sim.World.Players[0].Vision[sim.World.CellOf(x, y)] = Player.Visible;
            }
        }
    }

    private static void BuildBase(Simulation sim)
    {
        Build(sim, 0, "fabrication_hub", 5, 5);
        Build(sim, 0, "power_plant", 10, 5);
        Build(sim, 0, "power_plant", 13, 5);
        Build(sim, 0, "refinery", 5, 10);
        Build(sim, 0, "barracks", 10, 10);
        Build(sim, 0, "light_factory", 13, 10);
    }

    private static List<GameCommand> Think(Simulation sim)
    {
        List<GameCommand> output = [];
        AiMemory memory = sim.World.Players[0].Ai;
        memory.NextThinkTick = 0;
        AiController.Think(sim.View(0), memory, output);
        return output;
    }

    private static List<string> Queued(Simulation sim, List<GameCommand> commands) =>
        [.. commands.Where(command => command.Type == CommandType.QueueBuilding).Select(command => sim.Data.Buildings[command.TypeIndex].Id)];

    [Theory]
    [MemberData(nameof(Levels))]
    public void BuildOrdersUseKnownBuildings(Controller level) =>
        Assert.All(AiProfile.For(level).BuildOrder, id => Assert.True(TestWorld.Data.Building(id).IsBuildable));

    [Theory]
    [MemberData(nameof(Levels))]
    public void UnfoldsTheCrawlerFirst(Controller level)
    {
        Simulation sim = Create(level);
        Unit crawler = Spawn(sim, 0, "base_crawler", 6, 6);
        GameCommand command = Assert.Single(Think(sim), command => command.Type == CommandType.Deploy);
        Assert.Equal([crawler.Id], command.UnitIds);
    }

    [Fact]
    public void FirstRefineryGoesTowardsTheCrystalOnTheMap()
    {
        Simulation sim = Create(Controller.AiNormal, explored: false);
        Reveal(sim, 0, 0, 20);
        Build(sim, 0, "fabrication_hub", 9, 9);
        var situation = new Situation(new PlayerView(sim, 0), sim.World.Players[0].Ai, AiProfile.For(Controller.AiNormal));
        TilePoint site = new SitePlanner(situation).Find(sim.Data.Building("refinery"))!.Value;
        // The field starts at 29,29 and the middle of the hub is 10,10.
        Assert.True(site.X + site.Y > 20, $"The refinery went to {site}.");
    }

    [Fact]
    public void MovesTheCrawlerWhenTheGroundDoesNotFit()
    {
        Simulation sim = Create(Controller.AiNormal);
        Unit crawler = Spawn(sim, 0, "base_crawler", 30, 26);
        List<GameCommand> commands = Think(sim);
        Assert.DoesNotContain(commands, command => command.Type == CommandType.Deploy);
        GameCommand move = Assert.Single(commands, command => command.Type == CommandType.Move && command.UnitIds.Contains(crawler.Id));
        Assert.Equal(Terrain.Rock, sim.World.Terrain[sim.World.CellOf(move.X, move.Y)]);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void StartsWithPower(Controller level)
    {
        Simulation sim = Create(level);
        Build(sim, 0, "fabrication_hub", 5, 5);
        List<string> queued = Queued(sim, Think(sim));
        Assert.Equal("power_plant", queued[^1]);
        Assert.Equal(level != Controller.AiEasy, queued.Contains("foundation_slab"));
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void RebuildsALostRefinery(Controller level)
    {
        Simulation sim = Create(level);
        BuildBase(sim);
        Building refinery = sim.World.Buildings.First(building => building.Def.Id == "refinery");
        refinery.Health = 0;
        sim.World.RemoveDead();
        Assert.Equal("refinery", Queued(sim, Think(sim))[^1]);
    }

    [Fact]
    public void PlacesAFinishedBuildingOnFreeRock()
    {
        Simulation sim = Create(Controller.AiHard);
        BuildBase(sim);
        BuildingDef def = sim.Data.Building("radar");
        ProductionQueue queue = sim.QueueOf(0, sim.Data.Building("fabrication_hub"));
        queue.Items.Add(def.Index);
        queue.Ready = true;
        GameCommand place = Assert.Single(Think(sim), command => command.Type == CommandType.PlaceBuilding);
        Assert.Equal(def.Index, place.TypeIndex);
        for (int y = place.Y; y < place.Y + def.Height; y++)
        {
            for (int x = place.X; x < place.X + def.Width; x++)
            {
                Assert.Equal(Terrain.Rock, sim.World.Terrain[sim.World.CellOf(x, y)]);
                Assert.Equal(0, sim.World.BuildingAt[sim.World.CellOf(x, y)]);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void SendsIdleHarvestersToCrystal(Controller level)
    {
        Simulation sim = Create(level);
        BuildBase(sim);
        Unit harvester = Spawn(sim, 0, "harvester", 10, 14);
        GameCommand harvest = Assert.Single(Think(sim), command => command.Type == CommandType.Harvest);
        Assert.Equal([harvester.Id], harvest.UnitIds);
        Assert.True(sim.World.Crystal[sim.World.CellOf(harvest.X, harvest.Y)] > 0);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void SendsGuardsAgainstAnAttack(Controller level)
    {
        Simulation sim = Create(level);
        BuildBase(sim);
        Reveal(sim, 0, 0, 24);
        List<Unit> guards = SpawnMany(sim, 0, "trooper", 3, 15, 15);
        Spawn(sim, 1, "battle_tank", 18, 8);
        GameCommand defend = Assert.Single(Think(sim), command => command.Type == CommandType.AttackMove);
        Assert.Equal(guards.Select(unit => unit.Id), defend.UnitIds);
        Assert.Equal((18, 8), (defend.X, defend.Y));
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void AttacksTheEnemyBaseInGrowingWaves(Controller level)
    {
        Simulation sim = Create(level);
        AiMemory memory = sim.World.Players[0].Ai;
        BuildBase(sim);
        List<Unit> tanks = SpawnMany(sim, 0, "battle_tank", 6, 15, 15);
        Think(sim);
        Assert.Equal(WavePhase.None, memory.WavePhase);

        sim.World.Tick = LateTick;
        Think(sim);
        Assert.Equal(WavePhase.Gathering, memory.WavePhase);
        AiProfile profile = AiProfile.For(level);
        // Easy keeps the rest at home. The first tanks already cover what the wave asks for.
        Assert.Equal(tanks.Take(profile.AttacksWithAll ? tanks.Count : 2).Select(unit => unit.Id), memory.Wave);
        Assert.Equal(1, memory.WaveSeat);

        Assert.True(profile.NeededFor(1) > profile.NeededFor(0));
    }

    [Fact]
    public void AssaultGoesForAKnownBuilding()
    {
        Simulation sim = Create(Controller.AiNormal);
        AiMemory memory = sim.World.Players[0].Ai;
        BuildBase(sim);
        Building target = Build(sim, 1, "barracks", 50, 50);
        Reveal(sim, 45, 45, 10);
        List<Unit> tanks = SpawnMany(sim, 0, "battle_tank", 4, 48, 48);
        sim.World.Tick = LateTick;
        Think(sim);
        memory.WaveCell = sim.World.CellOf(48, 48);
        Think(sim);
        Assert.Equal(WavePhase.Assault, memory.WavePhase);
        List<GameCommand> commands = Think(sim);
        GameCommand attack = Assert.Single(commands, command => command.Type == CommandType.Attack);
        Assert.Equal(target.Id, attack.TargetId);
        Assert.Equal(tanks.Select(unit => unit.Id), attack.UnitIds);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void HuntsHarvesters(Controller level)
    {
        Simulation sim = Create(level);
        BuildBase(sim);
        SpawnMany(sim, 0, "armored_car", 3, 15, 15);
        Unit prey = Spawn(sim, 1, "harvester", 32, 32);
        Reveal(sim, 28, 28, 8);
        sim.World.Tick = AiProfile.For(level).FirstWaveTick - 1;
        Think(sim);
        Assert.Equal(AiProfile.For(level).RaidSize, sim.World.Players[0].Ai.Raid.Count);
        Assert.Contains(Think(sim), command => command.Type == CommandType.Attack && command.TargetId == prey.Id);
    }

    [Fact]
    public void SellsWhatItCanSpareForANewHarvester()
    {
        Simulation sim = Create(Controller.AiNormal);
        BuildBase(sim);
        Build(sim, 0, "heavy_factory", 16, 5);
        Building radar = Build(sim, 0, "radar", 5, 15);
        sim.Economy.UpdateTotals();
        // Just too little for a harvester, whatever the balance data says it costs.
        sim.World.Players[0].Cash = sim.Data.Units.Single(def => def.IsHarvester).Cost - 200;
        List<GameCommand> commands = Think(sim);
        GameCommand sell = Assert.Single(commands, command => command.Type == CommandType.SellBuilding);
        Assert.Equal(radar.Id, sell.TargetId);
        Assert.Contains(commands, command => command.Type == CommandType.QueueUnit && sim.Data.Units[command.TypeIndex].IsHarvester);
        Assert.DoesNotContain(commands, command => command.Type == CommandType.QueueBuilding);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void NeverGivesUpAndSellsTheBaseForSoldiers(Controller level)
    {
        Simulation sim = Create(level);
        Build(sim, 0, "fabrication_hub", 5, 5);
        Build(sim, 0, "power_plant", 10, 5);
        Building barracks = Build(sim, 0, "barracks", 10, 10);
        Building radar = Build(sim, 0, "radar", 13, 10);
        sim.Economy.UpdateTotals();
        sim.World.Players[0].Cash = 10;
        sim.World.Tick = LateTick;
        List<GameCommand> commands = [.. Think(sim), .. Think(sim)];
        Assert.DoesNotContain(commands, command => command.Type == CommandType.Surrender);
        Assert.Contains(commands, command => command.Type == CommandType.SellBuilding && command.TargetId == radar.Id);
        Assert.DoesNotContain(commands, command => command.Type == CommandType.SellBuilding && command.TargetId == barracks.Id);
    }

    [Fact]
    public void TheWaveLeavesTheStagingTileForTheTarget()
    {
        Simulation sim = Create(Controller.AiNormal);
        AiMemory memory = sim.World.Players[0].Ai;
        BuildBase(sim);
        Building target = Build(sim, 1, "barracks", 50, 50);
        Reveal(sim, 49, 49, 4);
        List<Unit> tanks = SpawnMany(sim, 0, "battle_tank", 4, 15, 15);
        sim.World.Tick = LateTick;
        Think(sim);
        int staging = memory.WaveCell;
        tanks.ForEach(tank => sim.Movement.PlaceAt(tank, staging));
        GameCommand advance = Assert.Single(Think(sim), command => command.Type == CommandType.AttackMove);
        Assert.Equal(WavePhase.Assault, memory.WavePhase);
        Assert.True(target.Covers(advance.X, advance.Y));
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void HarvestersLeaveTheSpotWhereTheMawSurfaces(Controller level)
    {
        Simulation sim = Create(level);
        BuildBase(sim);
        Reveal(sim, 24, 24, 16);
        Unit harvester = Spawn(sim, 0, "harvester", 31, 31);
        sim.World.Beasts.Add(new SandBeast
        {
            Id = sim.World.NextId++, Phase = SandBeastPhase.Surfacing, PhaseTicks = 60, TargetId = harvester.Id,
            X = harvester.X + WorldMath.TileSize, Y = harvester.Y,
        });
        GameCommand dodge = Assert.Single(Think(sim), command => command.UnitIds.Contains(harvester.Id));
        Assert.Equal(CommandType.Move, dodge.Type);
        Assert.True(Situation.Distance(new TilePoint(dodge.X, dodge.Y), new TilePoint(32, 31)) >= 4);
    }

    [Fact]
    public void HardFinishesOffTheWeakestEnemyInRange()
    {
        Simulation sim = Create(Controller.AiHard);
        BuildBase(sim);
        Reveal(sim, 0, 0, 24);
        SpawnMany(sim, 0, "battle_tank", 2, 15, 15);
        Spawn(sim, 1, "battle_tank", 17, 15);
        Unit weak = Spawn(sim, 1, "battle_tank", 17, 17);
        weak.Health = 60;
        Assert.Contains(Think(sim), command => command.Type == CommandType.Attack && command.TargetId == weak.Id);
    }

    /// <summary>Each factory used to buy what it could pay at once, and infantry took all the money.</summary>
    [Fact]
    public void SavesForTheUnitItHasDecidedOn()
    {
        Simulation sim = Create(Controller.AiNormal);
        Player player = sim.World.Players[0];
        BuildBase(sim);
        Build(sim, 0, "refinery", 9, 14);
        Build(sim, 0, "heavy_factory", 16, 5);
        SpawnMany(sim, 0, "harvester", 3, 20, 20);
        sim.Economy.UpdateTotals();
        UnitDef tank = sim.Data.Unit("battle_tank");
        player.Ai.NextFighter = tank.Index;
        player.Cash = AiProfile.For(Controller.AiNormal).Reserve + tank.Cost - 1;
        Assert.Empty(QueuedSoldiers());
        player.Cash++;
        Assert.Equal(["battle_tank"], QueuedSoldiers());

        // The scout is bought whatever the army needs.
        IEnumerable<string> QueuedSoldiers() => Think(sim).Where(command => command.Type == CommandType.QueueUnit)
            .Select(command => sim.Data.Units[command.TypeIndex].Id).Where(id => id != "scout");
    }

    [Theory]
    [InlineData(0, WavePhase.Assault)]
    [InlineData(4, WavePhase.None)]
    public void AWeakenedWaveOnlyTurnsBackFromAStrongerEnemy(int enemies, WavePhase expected)
    {
        Simulation sim = Create(Controller.AiNormal);
        AiMemory memory = sim.World.Players[0].Ai;
        BuildBase(sim);
        Build(sim, 1, "barracks", 50, 50);
        Reveal(sim, 42, 42, 14);
        memory.Wave.Add(Spawn(sim, 0, "battle_tank", 48, 48).Id);
        memory.WavePhase = WavePhase.Assault;
        memory.WaveSeat = 1;
        memory.WaveStartValue = 7000;
        memory.WaveCell = sim.World.CellOf(50, 50);
        memory.WavePhaseTick = sim.World.Tick = LateTick;
        SpawnMany(sim, 1, "battle_tank", enemies, 45, 45);
        Think(sim);
        Assert.Equal(expected, memory.WavePhase);
    }

    [Fact]
    public void WaitsForAnAlliedComputerOpponentAndThenAttacksWithIt()
    {
        Simulation sim = Create(Controller.AiNormal, 4, [0, 1, 0, 1]);
        AiMemory memory = sim.World.Players[0].Ai, ally = sim.World.Players[2].Ai;
        sim.World.Players[2].Controller = Controller.AiNormal;
        BuildBase(sim);
        SpawnMany(sim, 0, "battle_tank", 6, 15, 15);
        sim.World.Tick = AiProfile.For(Controller.AiNormal).FirstWaveTick;
        Think(sim);
        Assert.Equal(WavePhase.None, memory.WavePhase);
        ally.WavePhase = WavePhase.Gathering;
        ally.WaveSeat = 3;
        Think(sim);
        Assert.Equal((WavePhase.Gathering, 3), (memory.WavePhase, memory.WaveSeat));
    }

    [Fact]
    public void NeverAttacksAnAlly()
    {
        for (ulong seed = 0; seed < 20; seed++)
        {
            Simulation sim = Create(Controller.AiNormal, 4, [0, 1, 0, 1]);
            sim.Settings.Seed = seed;
            BuildBase(sim);
            SpawnMany(sim, 0, "battle_tank", 6, 15, 15);
            sim.World.Tick = LateTick;
            Think(sim);
            Assert.Contains(sim.World.Players[0].Ai.WaveSeat, new[] { 1, 3 });
        }
    }

    [Fact]
    public void JoinsTheAttackOfAnAlly()
    {
        for (ulong seed = 0; seed < 20; seed++)
        {
            // Too weak to go alone. Seat 3 is just as close as the enemy the ally fights.
            Simulation sim = Create(Controller.AiNormal, 4, [0, 1, 0, 1]);
            sim.Settings.Seed = seed;
            AiMemory memory = sim.World.Players[0].Ai;
            BuildBase(sim);
            SpawnMany(sim, 0, "battle_tank", 2, 15, 15);
            sim.World.Tick = LateTick;
            Think(sim);
            Assert.Equal(WavePhase.None, memory.WavePhase);
            SpawnMany(sim, 2, "battle_tank", 6, 55, 55);
            Think(sim);
            Assert.Equal(1, memory.WaveSeat);
        }
    }

    [Fact]
    public void HelpsAnAllyWhoseBaseIsAttacked()
    {
        Simulation sim = Create(Controller.AiNormal, 4, [0, 1, 0, 1]);
        BuildBase(sim);
        Build(sim, 2, "barracks", 56, 6);
        SpawnMany(sim, 0, "battle_tank", 2, 15, 15);
        Spawn(sim, 1, "battle_tank", 54, 9);
        Reveal(sim, 50, 2, 12);
        Assert.Contains(Think(sim), command => command.Type == CommandType.AttackMove && (command.X, command.Y) == (54, 9));
    }

    [Fact]
    public void FightsOnWhenOneOfSeveralEnemiesIsOut()
    {
        Simulation sim = Create(Controller.AiHard, 4);
        BuildBase(sim);
        SpawnMany(sim, 0, "battle_tank", 8, 15, 15);
        sim.World.Players[1].Eliminated = true;
        sim.World.Players[2].Eliminated = true;
        sim.World.Tick = LateTick;
        Think(sim);
        Assert.Equal(3, sim.World.Players[0].Ai.WaveSeat);
    }

    [Fact]
    public void BuildsWhatBeatsTheArmorItHasSeen()
    {
        UnitDef trooper = TestWorld.Data.Unit("trooper"), rockets = TestWorld.Data.Unit("rocket_trooper");
        int[] infantry = [50000, 0, 0, 0, 0], tanks = [0, 0, 50000, 0, 0];
        Assert.True(UnitProducer.Worth(trooper, infantry) > UnitProducer.Worth(rockets, infantry));
        Assert.True(UnitProducer.Worth(rockets, tanks) > UnitProducer.Worth(trooper, tanks));
    }

    /// <summary>The promise not to cheat: what happens in the fog must not change a single decision.</summary>
    [Theory]
    [MemberData(nameof(Levels))]
    public void HiddenThingsChangeNothing(Controller level)
    {
        foreach (bool explored in new[] { true, false })
        {
            Simulation plain = Create(level, explored: explored), busy = Create(level, explored: explored);
            foreach (Simulation sim in new[] { plain, busy })
            {
                BuildBase(sim);
                Reveal(sim, 0, 0, 24);
                SpawnMany(sim, 0, "battle_tank", 6, 15, 15);
                SpawnMany(sim, 0, "armored_car", 4, 15, 15);
                Spawn(sim, 0, "harvester", 10, 14);
                Spawn(sim, 0, "scout", 10, 14);
                sim.World.Players[0].Cash = 50000;
            }
            World world = busy.World;
            Build(busy, 1, "palace", 50, 50);
            Build(busy, 1, "rocket_turret", 28, 20);
            SpawnMany(busy, 1, "battle_tank", 10, 26, 10);
            SpawnMany(busy, 1, "harvester", 2, 32, 32);
            world.Players[1].Cash = 99999;
            world.Beasts.Add(new SandBeast { Id = world.NextId++, X = 30 * WorldMath.TileSize, Y = 30 * WorldMath.TileSize });
            world.Random.Next(100);
            for (int cell = 0; cell < world.CellCount; cell++)
            {
                world.Crystal[cell] /= 2;
            }

            for (int tick = 0; tick < 40000; tick += 400)
            {
                plain.World.Tick = busy.World.Tick = tick;
                Assert.Equal(Describe(Think(plain)), Describe(Think(busy)));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void ContinuesTheSameAfterLoading(Controller level)
    {
        Simulation sim = Create(level);
        BuildBase(sim);
        SpawnMany(sim, 0, "battle_tank", 6, 15, 15);
        Build(sim, 1, "palace", 50, 50);
        Reveal(sim, 48, 48, 8);
        sim.World.Tick = LateTick;
        Think(sim);
        Simulation copy = Simulation.Load(sim.Data, sim.Map, sim.Settings, sim.Save());
        for (int i = 1; i <= 50; i++)
        {
            sim.World.Tick = copy.World.Tick = LateTick + i * 100;
            Assert.Equal(Describe(Think(sim)), Describe(Think(copy)));
            Assert.Equal(sim.Checksum(), copy.Checksum());
        }
    }

    private static string Describe(List<GameCommand> commands)
    {
        var dumper = new StateDumper();
        foreach (GameCommand command in commands)
        {
            command.Sync(dumper);
        }
        return dumper.ToString();
    }
}
