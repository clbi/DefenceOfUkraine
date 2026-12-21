using System.Runtime.InteropServices;
using Godot;

namespace Sandbreaker.Game.Match;

/// <summary>One bit of fire, smoke, dust, light or debris. Distances are world pixels, times are seconds.</summary>
public struct Particle
{
    public Sprite Sprite;
    public int Frame;
    public Vector2 Position;
    public Vector2 Velocity;

    /// <summary>Share of the speed that is lost per second, roughly.</summary>
    public float Drag;

    /// <summary>Height above the ground, how fast it grows, and what pulls it down.</summary>
    public float Height;
    public float Climb;
    public float Gravity;

    /// <summary>Width on the map at the start and at the end.</summary>
    public float StartSize;
    public float EndSize;
    public Color StartColor;
    public Color EndColor;
    public float Rotation;
    public float Spin;

    /// <summary>Points the picture along the way it moves.</summary>
    public bool Aligned;
    public float Delay;
    public float Life;
    internal float Age;
}

/// <summary>
/// All particles of a match. Light is added to the picture and everything else is painted over it,
/// so the two are kept and drawn apart.
/// </summary>
public sealed class ParticleList
{
    private const int MaxParticles = 5000;
    private readonly List<Particle> _solid = [];
    private readonly List<Particle> _light = [];

    public int Count => _solid.Count + _light.Count;

    public void Add(in Particle particle)
    {
        if (_solid.Count < MaxParticles)
        {
            _solid.Add(particle);
        }
    }

    public void AddLight(in Particle particle)
    {
        if (_light.Count < MaxParticles)
        {
            _light.Add(particle);
        }
    }

    public void Advance(float delta)
    {
        Advance(_solid, delta);
        Advance(_light, delta);
    }

    public void DrawSolid(SpriteBatch batch) => Draw(_solid, batch, false);
    public void DrawLight(SpriteBatch batch) => Draw(_light, batch, true);

    private static void Advance(List<Particle> particles, float delta)
    {
        if (delta <= 0)
        {
            return;
        }
        Span<Particle> all = CollectionsMarshal.AsSpan(particles);
        int kept = 0;
        for (int i = 0; i < all.Length; i++)
        {
            ref Particle particle = ref all[i];
            if (particle.Delay > 0)
            {
                particle.Delay -= delta;
            }
            else
            {
                particle.Age += delta;
                if (particle.Age >= particle.Life)
                {
                    continue;
                }
                particle.Position += particle.Velocity * delta;
                particle.Velocity *= MathF.Exp(-particle.Drag * delta);
                particle.Climb -= particle.Gravity * delta;
                particle.Height += particle.Climb * delta;
                particle.Rotation += particle.Spin * delta;
                if (particle.Height < 0)
                {
                    // Debris bounces once or twice and then lies still.
                    particle.Height = 0;
                    particle.Climb *= -0.35f;
                    particle.Velocity *= 0.5f;
                    particle.Spin *= 0.5f;
                }
            }
            if (kept != i)
            {
                all[kept] = particle;
            }
            kept++;
        }
        particles.RemoveRange(kept, particles.Count - kept);
    }

    private static void Draw(List<Particle> particles, SpriteBatch batch, bool light)
    {
        foreach (ref readonly Particle particle in CollectionsMarshal.AsSpan(particles))
        {
            if (particle.Delay > 0)
            {
                continue;
            }
            float progress = particle.Age / particle.Life;
            // Things grow quickly at first and then slow down.
            float size = Mathf.Lerp(particle.StartSize, particle.EndSize, 1 - (1 - progress) * (1 - progress));
            Color color = particle.StartColor.Lerp(particle.EndColor, progress);
            Vector2 place = particle.Position - new Vector2(0, particle.Height);
            float rotation = particle.Aligned
                ? (particle.Velocity - new Vector2(0, particle.Climb)).Angle() : particle.Rotation;
            batch.Add(particle.Sprite, particle.Frame, place, rotation, color, size / particle.Sprite.Size.X, light);
        }
    }
}
