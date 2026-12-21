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
}

/// <summary>Turns the 20 steps per second of the simulation into smooth movement.</summary>
public sealed class Motion
{
    public const float WorldToPixels = (float)TerrainView.TilePixels / WorldMath.TileSize;
    private readonly Dictionary<int, MotionTrack> _tracks = [];
    private int _step;

    /// <summary>How far the drawing is between the last two steps, 0..1.</summary>
    public float Blend { get; set; }

    public static Vector2 ToPixels(int worldX, int worldY) => new(worldX * WorldToPixels, worldY * WorldToPixels);
    public static Vector2I ToWorld(Vector2 pixels) => new((int)(pixels.X / WorldToPixels), (int)(pixels.Y / WorldToPixels));
    public static Vector2I ToTile(Vector2 pixels) =>
        new(Mathf.FloorToInt(pixels.X / TerrainView.TilePixels), Mathf.FloorToInt(pixels.Y / TerrainView.TilePixels));

    public static float ToRadians(int angle) => angle * MathF.Tau / WorldMath.FullTurn;

    public MotionTrack Track(int id) => _tracks.TryGetValue(id, out MotionTrack? track) ? track : _tracks[id] = new MotionTrack();

    public Vector2 PositionOf(Unit unit) => Between(unit.PreviousX, unit.PreviousY, unit.X, unit.Y);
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

    public void AfterStep(World world)
    {
        _step++;
        foreach (Unit unit in world.Units)
        {
            MotionTrack track = Follow(unit.Id, unit.Facing, unit.TurretFacing);
            track.Moving = unit.X != unit.PreviousX || unit.Y != unit.PreviousY;
            track.WalkSteps = track.Moving ? track.WalkSteps + 1 : 0;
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
