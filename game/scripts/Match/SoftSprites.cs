using Godot;

namespace Sandbreaker.Game.Match;

/// <summary>
/// Soft pictures for light, fire, smoke and dust. They are computed instead of drawn, because
/// they are only ever seen scaled, tinted and on top of each other.
/// </summary>
public sealed class SoftSprites
{
    private const int PuffKinds = 4;
    private const int ChunkKinds = 4;

    /// <summary>Light that fades out from the middle. 128 px across.</summary>
    public Sprite Glow { get; }

    /// <summary>Clouds with ragged edges, one per frame. 64 px across.</summary>
    public Sprite Puff { get; }

    /// <summary>A thin circle for shock waves. 128 px across.</summary>
    public Sprite Ring { get; }

    /// <summary>A short line that points east.</summary>
    public Sprite Streak { get; }

    /// <summary>A star with four points for glittering crystals.</summary>
    public Sprite Glint { get; }

    /// <summary>Broken pieces of metal and stone, one per frame.</summary>
    public Sprite Chunk { get; }

    /// <param name="pack">Copies a picture to the atlas and returns its place.</param>
    public SoftSprites(Func<Image, Vector2> pack)
    {
        Glow = Make(128, 128, 1, (x, y, _) => MathF.Pow(Math.Max(0, 1 - MathF.Sqrt(x * x + y * y)), 2.2f));
        Ring = Make(128, 128, 1, (x, y, _) =>
            MathF.Exp(-MathF.Pow((MathF.Sqrt(x * x + y * y) - 0.85f) / 0.055f, 2)));
        Streak = Make(32, 8, 1, (x, y, _) => Math.Max(0, 1 - y * y * 1.6f) * Smooth(-1, 0.7f, x) * (1 - Smooth(0.85f, 1, x)));
        Glint = Make(32, 32, 1, (x, y, _) =>
            Math.Clamp((0.035f / (Math.Abs(x) + 0.03f) * 0.035f / (Math.Abs(y) + 0.03f) - 0.002f) * 3f, 0, 1)
            * Math.Max(0, 1 - MathF.Sqrt(x * x + y * y)));

        var noise = new FastNoiseLite { Seed = 11, Frequency = 0.045f, FractalOctaves = 4 };
        Puff = Make(64, 64, PuffKinds, (x, y, kind) =>
        {
            float bumps = noise.GetNoise3D(x * 32, y * 32, kind * 60) * 0.55f;
            float body = 1 - Smooth(0.35f, 0.85f, MathF.Sqrt(x * x + y * y) + bumps);
            float edge = 1 - Smooth(0.8f, 1, MathF.Sqrt(x * x + y * y));
            return body * edge * (0.75f + noise.GetNoise3D(x * 60, y * 60, kind * 90 + 500) * 0.5f);
        });
        Chunk = Make(8, 8, ChunkKinds, (x, y, kind) =>
        {
            float angle = MathF.Atan2(y, x);
            float edge = 0.55f + 0.3f * MathF.Sin(angle * (2 + kind) + kind) + 0.1f * MathF.Sin(angle * 5);
            return x * x + y * y < edge * edge ? 1 : 0;
        });

        Sprite Make(int width, int height, int frames, Func<float, float, int, float> alpha)
        {
            Image image = Image.CreateEmpty(width * frames, height, false, Image.Format.Rgba8);
            for (int frame = 0; frame < frames; frame++)
            {
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        // Both coordinates run from -1 to 1 across the picture.
                        float a = alpha((x + 0.5f) * 2 / width - 1, (y + 0.5f) * 2 / height - 1, frame);
                        image.SetPixel(frame * width + x, y, new Color(1, 1, 1, Math.Clamp(a, 0, 1)));
                    }
                }
            }
            return new Sprite { Origin = pack(image), Size = new Vector2(width, height), Frames = frames };
        }
    }

    private static float Smooth(float from, float to, float value)
    {
        float t = Math.Clamp((value - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }
}
