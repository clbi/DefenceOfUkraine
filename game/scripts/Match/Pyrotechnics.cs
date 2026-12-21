using Godot;

namespace Sandbreaker.Game.Match;

/// <summary>Builds explosions, smoke, dust and sparks out of particles.</summary>
public sealed class Pyrotechnics(ParticleList particles)
{
    public static readonly Color Sand = new(0.86f, 0.68f, 0.42f);
    public static readonly Color Stone = new(0.55f, 0.44f, 0.37f);
    private static readonly Color Fire = new(1, 0.62f, 0.2f);
    private static readonly Color Clear = new(0, 0, 0, 0);

    /// <summary>Everything drifts a little to the east.</summary>
    private static readonly Vector2 Wind = new(9, -3);

    private readonly SoftSprites _soft = ArtLibrary.Instance.Soft;

    /// <param name="size">1 for a tank. Small hits are around 0.4 and buildings 2.</param>
    /// <param name="ground">Color of the dust that is thrown up.</param>
    public void Explode(Vector2 place, float size, Color ground, float delay = 0)
    {
        Light(place, 200 * size, new Color(1, 0.5f, 0.16f, 0.5f), 0.5f, delay);
        Light(place, 64 * size, new Color(1, 0.9f, 0.7f, 0.9f), 0.12f, delay);
        if (size >= 0.8f)
        {
            particles.AddLight(new Particle
            {
                Sprite = _soft.Ring, Position = place, StartSize = 14 * size, EndSize = 130 * size,
                StartColor = new Color(1, 0.8f, 0.55f, 0.45f), EndColor = Clear, Life = 0.38f, Delay = delay,
            });
        }

        int dust = Count(5 * size);
        for (int i = 0; i < dust; i++)
        {
            Vector2 way = Vector2.FromAngle(i * MathF.Tau / dust + Range(-0.3f, 0.3f));
            Puff(place + way * 5 * size, way * Range(30, 60) * size, 20 * size, 55 * size,
                ground with { A = 0.5f }, ground with { A = 0 }, Range(0.7f, 1.2f), delay);
        }

        int smoke = Count(5 * size);
        for (int i = 0; i < smoke; i++)
        {
            Smoke(place + Scatter(9 * size), 24 * size, Range(1.3f, 2.4f), delay + Range(0.08f, 0.3f), 0.55f);
        }

        int fire = Count(9 * size);
        for (int i = 0; i < fire; i++)
        {
            Vector2 way = Scatter(1);
            Puff(place + way * 5 * size, way * Range(20, 85) * size, 15 * size, Range(28, 44) * size,
                new Color(1, 0.56f, 0.14f), new Color(0.32f, 0.07f, 0.02f, 0), Range(0.3f, 0.6f), delay + Range(0, 0.08f));
            particles.AddLight(new Particle
            {
                Sprite = _soft.Puff, Frame = RandomFrame(_soft.Puff), Position = place + way * 4 * size, Velocity = way * Range(15, 60) * size,
                Drag = 4, Rotation = Range(0, MathF.Tau), StartSize = 14 * size, EndSize = Range(20, 34) * size,
                StartColor = new Color(0.9f, 0.5f, 0.18f, 0.42f), EndColor = new Color(0.7f, 0.12f, 0, 0), Life = Range(0.2f, 0.42f), Delay = delay,
            });
        }
        Sparks(place, Count(9 * size), 170 * MathF.Sqrt(size), delay);
        if (size >= 0.6f)
        {
            Debris(place, Count(7 * size), size, new Color(0.17f, 0.15f, 0.14f), delay);
        }
    }

    /// <summary>A bullet or small shell that hits something.</summary>
    public void Impact(Vector2 place, Color ground, float delay = 0)
    {
        Light(place, 26, new Color(1, 0.8f, 0.45f, 0.7f), 0.12f, delay);
        Sparks(place, 3, 90, delay);
        Puff(place, new Vector2(Range(-8, 8), -14), 5, 15, ground with { A = 0.55f }, ground with { A = 0 }, 0.45f, delay);
    }

    /// <summary>Flash at the end of a barrel.</summary>
    public void Muzzle(Vector2 place, float angle, float size)
    {
        Light(place, 85 * size, new Color(1, 0.75f, 0.4f, 0.6f), 0.13f, 0);
        Light(place, 26 * size, new Color(1, 0.95f, 0.8f), 0.08f, 0);
        if (size >= 0.8f)
        {
            Vector2 way = Vector2.FromAngle(angle);
            for (int i = 0; i < 3; i++)
            {
                Puff(place, way * Range(15, 55), 7 * size, 22 * size, new Color(0.75f, 0.7f, 0.65f, 0.4f),
                    new Color(0.6f, 0.57f, 0.55f, 0), Range(0.4f, 0.8f), 0);
            }
        }
    }

    /// <summary>A streak of light from a gun without a projectile in the simulation.</summary>
    public void Tracer(Vector2 from, Vector2 to, float seconds)
    {
        particles.AddLight(new Particle
        {
            Sprite = _soft.Streak, Position = from, Velocity = (to - from) / seconds, Aligned = true, StartSize = 20, EndSize = 20,
            StartColor = new Color(1, 0.85f, 0.5f), EndColor = new Color(1, 0.7f, 0.35f, 0.8f), Life = seconds,
        });
    }

    public void Light(Vector2 place, float size, Color color, float life, float delay)
    {
        particles.AddLight(new Particle
        {
            Sprite = _soft.Glow, Position = place, StartSize = size, EndSize = size * 1.1f,
            StartColor = color, EndColor = color with { A = 0 }, Life = life, Delay = delay,
        });
    }

    /// <summary>Dark smoke that rises and drifts with the wind.</summary>
    public void Smoke(Vector2 place, float size, float life, float delay = 0, float strength = 0.5f)
    {
        float shade = Range(0.1f, 0.2f);
        particles.Add(new Particle
        {
            Sprite = _soft.Puff, Frame = RandomFrame(_soft.Puff), Position = place, Velocity = Wind + Scatter(5), Climb = Range(14, 26),
            Rotation = Range(0, MathF.Tau), Spin = Range(-0.6f, 0.6f), StartSize = size * 0.55f, EndSize = size * 1.9f,
            StartColor = new Color(shade, shade * 0.95f, shade * 0.9f, strength), EndColor = new Color(shade * 2, shade * 2, shade * 2, 0),
            Life = life, Delay = delay,
        });
    }

    /// <summary>A small flame on something that is badly damaged.</summary>
    public void Flame(Vector2 place)
    {
        particles.AddLight(new Particle
        {
            Sprite = _soft.Puff, Frame = RandomFrame(_soft.Puff), Position = place + Scatter(3), Climb = Range(16, 30), Rotation = Range(0, MathF.Tau),
            StartSize = Range(9, 14), EndSize = 4, StartColor = new Color(1, 0.6f, 0.2f, 0.95f), EndColor = new Color(0.8f, 0.12f, 0, 0), Life = Range(0.35f, 0.6f),
        });
        Light(place, 46, Fire with { A = 0.22f }, 0.35f, 0);
    }

    public void Dust(Vector2 place, Vector2 velocity, float size, Color color, float strength = 0.3f) =>
        Puff(place, velocity + Wind * 0.5f, size * 0.5f, size * 1.7f, color with { A = strength }, color with { A = 0 }, Range(0.7f, 1.3f), 0);

    /// <summary>A cloud in any color, such as gas.</summary>
    public void Cloud(Vector2 place, float radius, int count, Color color, float life)
    {
        for (int i = 0; i < count; i++)
        {
            Puff(place + Scatter(radius * 0.6f), Scatter(12) + Wind * 0.4f, radius * 0.7f, radius * 1.4f, color, color with { A = 0 }, Range(0.6f, 1) * life, 0);
        }
    }

    public void Sparks(Vector2 place, int count, float speed, float delay = 0)
    {
        for (int i = 0; i < count; i++)
        {
            particles.AddLight(new Particle
            {
                Sprite = _soft.Streak, Position = place, Velocity = Scatter(1).Normalized() * Range(0.3f, 1) * speed, Drag = 3.5f, Climb = Range(10, 60), Gravity = 160,
                Aligned = true, StartSize = Range(8, 15), EndSize = 3, StartColor = new Color(1, 0.85f, 0.5f), EndColor = new Color(1, 0.3f, 0.05f, 0),
                Life = Range(0.25f, 0.6f), Delay = delay,
            });
        }
    }

    public void Debris(Vector2 place, int count, float size, Color color, float delay = 0)
    {
        for (int i = 0; i < count; i++)
        {
            float shade = Range(0.7f, 1.4f);
            var tint = new Color(color.R * shade, color.G * shade, color.B * shade);
            particles.Add(new Particle
            {
                Sprite = _soft.Chunk, Frame = RandomFrame(_soft.Chunk), Position = place, Velocity = Scatter(75) * MathF.Sqrt(size), Drag = 0.6f,
                Climb = Range(50, 130) * MathF.Sqrt(size), Gravity = 260, Rotation = Range(0, MathF.Tau), Spin = Range(-14, 14),
                StartSize = Range(3, 7) * MathF.Sqrt(size), EndSize = Range(3, 5), StartColor = tint, EndColor = tint with { A = 0.2f }, Life = Range(1, 1.9f), Delay = delay,
            });
        }
    }

    private void Puff(Vector2 place, Vector2 velocity, float startSize, float endSize, Color start, Color end, float life, float delay)
    {
        particles.Add(new Particle
        {
            Sprite = _soft.Puff, Frame = RandomFrame(_soft.Puff), Position = place, Velocity = velocity, Drag = 3, Rotation = Range(0, MathF.Tau), Spin = Range(-0.8f, 0.8f),
            StartSize = startSize, EndSize = endSize, StartColor = start, EndColor = end, Life = life, Delay = delay,
        });
    }

    private static int Count(float number) => Math.Max(1, (int)MathF.Round(number));
    private static int RandomFrame(Sprite sprite) => System.Random.Shared.Next(sprite.Frames);
    private static float Range(float from, float to) => from + (to - from) * System.Random.Shared.NextSingle();
    private static Vector2 Scatter(float radius) => Vector2.FromAngle(Range(0, MathF.Tau)) * MathF.Sqrt(System.Random.Shared.NextSingle()) * radius;
}
