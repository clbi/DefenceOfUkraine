using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.Scenario;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Systems;

/// <summary>Fog of war. Allies share everything they see.</summary>
internal sealed class VisionSystem(Simulation sim)
{
    private const int UpdateInterval = 5;
    private const int DetectionTiles = 2;
    private readonly Dictionary<int, (int X, int Y)[]> _circles = [];

    public void UpdateAll()
    {
        foreach (Player player in sim.World.Players)
        {
            UpdatePlayer(player);
        }
    }

    /// <summary>One player per tick, so the work is spread out.</summary>
    public void Update()
    {
        int seat = sim.World.Tick % UpdateInterval;
        if (seat < sim.World.Players.Length)
        {
            UpdatePlayer(sim.World.Players[seat]);
        }
    }

    private void UpdatePlayer(Player player)
    {
        if (!player.IsActive)
        {
            return;
        }
        World world = sim.World;
        byte[] vision = player.Vision;
        for (int cell = 0; cell < vision.Length; cell++)
        {
            if (vision[cell] == Player.Visible)
            {
                vision[cell] = Player.Explored;
            }
        }
        foreach (Unit unit in world.Units)
        {
            if (world.AreAllies(player.Seat, unit.Owner))
            {
                Reveal(vision, world.CellX(unit.Cell), world.CellY(unit.Cell), unit.Def.SightTiles);
            }
        }
        foreach (Building building in world.Buildings)
        {
            if (world.AreAllies(player.Seat, building.Owner))
            {
                Reveal(vision, building.TileX + building.Def.Width / 2, building.TileY + building.Def.Height / 2,
                    building.Def.SightTiles);
            }
        }
        for (int seat = 0; seat < (sim.Mission?.Def.Seats.Count ?? 0); seat++)
        {
            if (world.AreAllies(player.Seat, seat))
            {
                foreach (MissionWatch watch in sim.Mission!.Def.Seats[seat].Watch)
                {
                    TilePoint place = sim.Mission.Point(watch.At);
                    Reveal(vision, place.X, place.Y, watch.Radius);
                }
            }
        }
    }

    private void Reveal(byte[] vision, int centerX, int centerY, int radius)
    {
        World world = sim.World;
        foreach ((int dx, int dy) in Circle(radius))
        {
            int x = centerX + dx, y = centerY + dy;
            if (world.InBounds(x, y))
            {
                vision[world.CellOf(x, y)] = Player.Visible;
            }
        }
    }

    private (int X, int Y)[] Circle(int radius)
    {
        if (!_circles.TryGetValue(radius, out var circle))
        {
            var points = new List<(int, int)>();
            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y <= radius * radius + radius)
                    {
                        points.Add((x, y));
                    }
                }
            }
            _circles[radius] = circle = [.. points];
        }
        return circle;
    }

    public bool IsCellVisible(int seat, int cell) => sim.World.Players[seat].Vision[cell] == Player.Visible;

    /// <summary>A cloaked unit is only seen by enemies standing close to it.</summary>
    public bool IsDetected(Unit unit, int seat)
    {
        World world = sim.World;
        int x = world.CellX(unit.Cell), y = world.CellY(unit.Cell);
        foreach (Unit other in world.Units)
        {
            if (!other.IsCarried && world.AreAllies(seat, other.Owner)
                && Math.Abs(world.CellX(other.Cell) - x) <= DetectionTiles && Math.Abs(world.CellY(other.Cell) - y) <= DetectionTiles)
            {
                return true;
            }
        }
        return false;
    }

    public bool CanTarget(int seat, Unit unit) =>
        !unit.IsDead && !unit.IsCarried && IsCellVisible(seat, unit.Cell) && (!unit.Def.Cloaked || IsDetected(unit, seat));
}
