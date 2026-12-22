using Godot;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>Adds light to the picture: fire, projectiles and the glow of the crystals.</summary>
public partial class LightLayer : Node2D
{
    private static readonly Color CrystalLight = new(0.55f, 0.25f, 1);
    private static readonly Color RichCrystalLight = new(0.1f, 0.75f, 0.9f);

    private readonly SpriteBatch _batch = new(ArtLibrary.Instance);
    private readonly SoftSprites _soft = ArtLibrary.Instance.Soft;
    private readonly IMatchSession _session;
    private readonly Sight _sight;
    private readonly Motion _motion;
    private readonly ParticleList _particles;
    private float _time;

    public LightLayer(IMatchSession session, Sight sight, Motion motion, ParticleList particles)
    {
        _session = session;
        _sight = sight;
        _motion = motion;
        _particles = particles;
        SpriteBatch.Prepare(this, TextureFilterEnum.Linear);
    }

    private World World => _session.Simulation.World;

    public void Refresh(Rect2 view, double delta)
    {
        _time += (float)delta;
        _batch.Area = view;
        QueueRedraw();
    }

    public override void _Draw()
    {
        _batch.Clear();
        if (App.App.Instance.Edition.InDesert)
        {
            DrawCrystals();
        }
        foreach (Projectile shot in World.Projectiles)
        {
            if (_sight.SeesPoint(shot.X, shot.Y))
            {
                DrawShot(shot);
            }
        }
        _particles.DrawLight(_batch);
        _batch.Flush(this);
    }

    private void DrawShot(Projectile shot)
    {
        WeaponDef weapon = _session.Simulation.Data.Weapons[shot.WeaponIndex];
        Vector2 position = _motion.PositionOf(shot);
        if (weapon.Effect == WeaponEffect.Convert)
        {
            _batch.Add(_soft.Glow, 0, position, 0, new Color(0.3f, 0.9f, 0.3f, 0.35f), 0.5f, light: true);
            return;
        }
        Vector2 way = new Vector2(shot.X - shot.PreviousX, shot.Y - shot.PreviousY).Normalized();
        float flicker = 0.85f + 0.15f * MathF.Sin(_time * 60 + shot.Id);
        _batch.Add(_soft.Glow, 0, position - way * 6, 0, new Color(1, 0.6f, 0.25f, 0.5f * flicker), 0.45f, light: true);
        _batch.Add(_soft.Glow, 0, position - way * 7, 0, new Color(1, 0.9f, 0.65f, 0.9f), 0.11f, light: true);
    }

    /// <summary>A slow pulse over the fields and a glint here and there.</summary>
    private void DrawCrystals()
    {
        Vector2I first = Motion.ToTile(_batch.Area.Position) - Vector2I.One, last = Motion.ToTile(_batch.Area.End) + Vector2I.One;
        for (int y = Math.Max(first.Y, 0); y <= Math.Min(last.Y, World.Height - 1); y++)
        {
            for (int x = Math.Max(first.X, 0); x <= Math.Min(last.X, World.Width - 1); x++)
            {
                int cell = World.CellOf(x, y);
                if (World.Crystal[cell] <= 0 || !_sight.IsExplored(cell))
                {
                    continue;
                }
                float share = (float)World.Crystal[cell] / World.CrystalMax[cell];
                Color light = World.Terrain[cell] == Terrain.RichCrystal ? RichCrystalLight : CrystalLight;
                Vector2 center = new Vector2(x + 0.5f, y + 0.5f) * TerrainView.TilePixels;
                float pulse = 0.75f + 0.25f * MathF.Sin(_time * 1.3f + x * 0.7f + y * 0.45f);
                _batch.Add(_soft.Glow, 0, center, 0, light with { A = 0.17f * pulse * (0.3f + 0.7f * share) }, 0.75f, light: true);

                // Each tile glints for a moment every few seconds, at its own time and place.
                uint seed = (uint)cell * 2654435761u;
                float turn = (_time / 5 + (seed & 1023) / 1023f) % 1;
                if (turn < 0.09f && _sight.SeesCell(cell))
                {
                    Vector2 spot = center + new Vector2((seed >> 10 & 31) - 15.5f, (seed >> 16 & 31) - 15.5f) * 0.8f;
                    float strength = MathF.Sin(turn / 0.09f * MathF.PI) * (0.4f + 0.6f * share);
                    _batch.Add(_soft.Glint, 0, spot, 0, new Color(1, 1, 1, strength), 1.1f, light: true);
                }
            }
        }
    }
}
