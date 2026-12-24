using Godot;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>What the screen remembers about a unit or building between steps.</summary>
public sealed class MotionTrack
{
    public int PreviousFacing;
    public int Facing;
    public int PreviousTurret;
    public int Turret;

    /// <summary>Steps spent walking, for the walk animation.</summary>
    public int WalkSteps;
    public bool Moving;
    public int LastFireTick = -1000;
    public int LastTrackX;
    public int LastTrackY;
    public HarvestPhase HarvestPhase;
    public int PassengerId;
    internal int SeenTick;

    /// <summary>How far a soldier has climbed down into a trench, 0..1.</summary>
    internal float PreviousDepth;
    internal float Depth;
}

/// <summary>Turns the 20 steps per second of the simulation into smooth movement.</summary>
public sealed class Motion
{
    public const float WorldToPixels = (float)TerrainView.TilePixels / WorldMath.TileSize;
    private const float ClimbPerStep = 0.2f;

    /// <summary>How much of a soldier is below the edge of a trench, in world pixels. About up to the waist.</summary>
    private const float TrenchDepth = 8.5f;

    /// <summary>From the middle line of a trench to the edge nearest the camera, where soldiers are cut off.</summary>
    private const float TrenchEdge = 4.5f;

    /// <summary>How far a trench goes on past the middle of its last tile.</summary>
    private const float TrenchEnd = 2;

    /// <summary>How much of the distance to the middle line of a trench is left.</summary>
    private const float TrenchWidth = 0.3f;
    private const float TrenchStagger = 3.5f;
    private readonly Dictionary<int, MotionTrack> _tracks = [];
    private Simulation.Simulation? _simulation;
    private int _step;

    /// <summary>How far the drawing is between the last two steps, 0..1.</summary>
    public float Blend { get; set; }

    public static Vector2 ToPixels(int worldX, int worldY) => new(worldX * WorldToPixels, worldY * WorldToPixels);
    public static Vector2I ToWorld(Vector2 pixels) => new((int)(pixels.X / WorldToPixels), (int)(pixels.Y / WorldToPixels));
    public static Vector2I ToTile(Vector2 pixels) =>
        new(Mathf.FloorToInt(pixels.X / TerrainView.TilePixels), Mathf.FloorToInt(pixels.Y / TerrainView.TilePixels));

    public static float ToRadians(int angle) => angle * MathF.Tau / WorldMath.FullTurn;

    public MotionTrack Track(int id) => _tracks.TryGetValue(id, out MotionTrack? track) ? track : _tracks[id] = new MotionTrack();

    public Vector2 PositionOf(Unit unit)
    {
        Vector2 place = Between(unit.PreviousX, unit.PreviousY, unit.X, unit.Y);
        if (!unit.Def.IsInfantry || !_tracks.TryGetValue(unit.Id, out MotionTrack? track))
        {
            return place;
        }
        float depth = Mathf.Lerp(track.PreviousDepth, track.Depth, Blend);
        return depth > 0 ? place.Lerp(InTrench(unit, place), depth) : place;
    }

    /// <summary>How much of a unit is hidden below the ground, in world pixels. 0 unless it is a soldier in a trench.</summary>
    public float SunkOf(Unit unit) => unit.Def.IsInfantry && _tracks.TryGetValue(unit.Id, out MotionTrack? track)
        ? Mathf.Lerp(track.PreviousDepth, track.Depth, Blend) * TrenchDepth
        : 0;

    /// <summary>Lines soldiers up along the narrow trench instead of in the four corners of the tile.</summary>
    private Vector2 InTrench(Unit unit, Vector2 place)
    {
        World world = _simulation!.World;
        int x = world.CellX(unit.Cell), y = world.CellY(unit.Cell);
        Vector2 center = new Vector2(x + 0.5f, y + 0.5f) * TerrainView.TilePixels;
        Vector2 offset = place - center;
        bool west = IsTrench(x - 1, y), east = IsTrench(x + 1, y), north = IsTrench(x, y - 1), south = IsTrench(x, y + 1);
        bool alongX = west || east, alongY = north || south;
        if (alongX)
        {
            offset = new Vector2(Within(offset.X + Math.Sign(offset.Y) * TrenchStagger, west, east), offset.Y * TrenchWidth);
        }
        else if (alongY)
        {
            offset = new Vector2(offset.X * TrenchWidth, Within(offset.Y + Math.Sign(offset.X) * TrenchStagger, north, south));
        }
        else
        {
            offset *= 0.5f;
        }
        return center + offset + new Vector2(0, TrenchEdge);

        // Nobody stands beyond the end of the trench.
        static float Within(float along, bool openBefore, bool openAfter) =>
            Math.Clamp(along, openBefore ? float.MinValue : -TrenchEnd, openAfter ? float.MaxValue : TrenchEnd);

        bool IsTrench(int tileX, int tileY) => world.InBounds(tileX, tileY) && _simulation.IsTrench(world.CellOf(tileX, tileY));
    }

    public Vector2 PositionOf(Projectile shot) => Between(shot.PreviousX, shot.PreviousY, shot.X, shot.Y);
    public Vector2 PositionOf(SandBeast beast) => Between(beast.PreviousX, beast.PreviousY, beast.X, beast.Y);

    public float FacingOf(int id)
    {
        MotionTrack track = Track(id);
        return Turn(track.PreviousFacing, track.Facing);
    }

    public float TurretOf(int id)
    {
        MotionTrack track = Track(id);
        return Turn(track.PreviousTurret, track.Turret);
    }

    public void AfterStep(Simulation.Simulation simulation)
    {
        _simulation = simulation;
        World world = simulation.World;
        _step++;
        foreach (Unit unit in world.Units)
        {
            MotionTrack track = Follow(unit.Id, unit.Facing, unit.TurretFacing);
            track.Moving = unit.X != unit.PreviousX || unit.Y != unit.PreviousY;
            track.WalkSteps = track.Moving ? track.WalkSteps + 1 : 0;
            track.PreviousDepth = track.Depth;
            track.Depth = Mathf.MoveToward(track.Depth, simulation.IsInTrench(unit) ? 1 : 0, ClimbPerStep);
        }
        foreach (Building building in world.Buildings)
        {
            if (building.Def.WeaponDef is not null)
            {
                Follow(building.Id, 0, building.TurretFacing);
            }
        }
        if (_step % 200 == 0)
        {
            foreach (int gone in _tracks.Where(entry => entry.Value.SeenTick < _step - 1).Select(entry => entry.Key).ToList())
            {
                _tracks.Remove(gone);
            }
        }
    }

    private MotionTrack Follow(int id, int facing, int turret)
    {
        MotionTrack track = Track(id);
        bool isNew = track.SeenTick == 0;
        track.SeenTick = _step;
        track.PreviousFacing = isNew ? facing : track.Facing;
        track.PreviousTurret = isNew ? turret : track.Turret;
        track.Facing = facing;
        track.Turret = turret;
        return track;
    }

    private Vector2 Between(int previousX, int previousY, int x, int y) =>
        ToPixels(previousX, previousY).Lerp(ToPixels(x, y), Blend);

    private float Turn(int from, int to) => ToRadians(from) + ToRadians(WorldMath.AngleDelta(from, to)) * Blend;
}
