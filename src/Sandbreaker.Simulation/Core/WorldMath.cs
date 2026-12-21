namespace Sandbreaker.Simulation.Core;

/// <summary>Integer geometry. One tile is 1024 world units and one full turn is 1024 angle units.</summary>
public static class WorldMath
{
    public const int TileSize = 1024;
    public const int HalfTile = TileSize / 2;
    public const int FullTurn = 1024;
    public const int TicksPerSecond = 20;

    /// <summary>First quadrant of sin, scaled by 1024, for angles 0..256.</summary>
    private static readonly int[] QuarterSine = BuildQuarterSine();

    private static int[] BuildQuarterSine()
    {
        // Rotates a unit vector by one angle step per entry in 30-bit fixed point,
        // so the table is identical on every machine.
        const long one = 1L << 30;
        const long cosStep = 1073721611; // cos(2*pi/1024) * 2^30
        const long sinStep = 6588356;    // sin(2*pi/1024) * 2^30
        var table = new int[FullTurn / 4 + 1];
        long c = one, s = 0;
        for (int i = 0; i < table.Length; i++)
        {
            table[i] = (int)Math.Clamp((s * 1024 + one / 2) >> 30, 0, 1024);
            long nextC = (c * cosStep - s * sinStep) >> 30;
            long nextS = (s * cosStep + c * sinStep) >> 30;
            c = nextC;
            s = nextS;
        }
        table[^1] = 1024;
        return table;
    }

    public static int NormalizeAngle(int angle) => angle & (FullTurn - 1);

    /// <summary>Sine scaled by 1024. Angle 0 points east and angles grow clockwise (y points down).</summary>
    public static int Sin(int angle)
    {
        angle = NormalizeAngle(angle);
        return (angle >> 8) switch
        {
            0 => QuarterSine[angle],
            1 => QuarterSine[512 - angle],
            2 => -QuarterSine[angle - 512],
            _ => -QuarterSine[1024 - angle],
        };
    }

    public static int Cos(int angle) => Sin(angle + FullTurn / 4);

    /// <summary>Angle of a vector, found by binary search in the sine table.</summary>
    public static int AngleOf(int dx, int dy)
    {
        if (dx == 0 && dy == 0)
        {
            return 0;
        }
        long ax = Math.Abs((long)dx), ay = Math.Abs((long)dy);
        int low = 0, high = FullTurn / 4;
        while (low < high)
        {
            int mid = (low + high) / 2;
            // tan(mid) < ay/ax  <=>  sin(mid)*ax < cos(mid)*ay
            if (QuarterSine[mid] * ax < QuarterSine[256 - mid] * ay)
            {
                low = mid + 1;
            }
            else
            {
                high = mid;
            }
        }
        int angle = dx >= 0 ? low : 512 - low;
        return NormalizeAngle(dy >= 0 ? angle : -angle);
    }

    /// <summary>Signed shortest turn from one angle to another, in -512..511.</summary>
    public static int AngleDelta(int from, int to) => ((to - from + 512) & 1023) - 512;

    public static int TurnTowards(int from, int to, int maxStep)
    {
        int delta = AngleDelta(from, to);
        return NormalizeAngle(from + Math.Clamp(delta, -maxStep, maxStep));
    }

    public static long DistanceSquared(int x1, int y1, int x2, int y2)
    {
        long dx = x1 - x2, dy = y1 - y2;
        return dx * dx + dy * dy;
    }

    public static int Distance(int x1, int y1, int x2, int y2) => (int)Sqrt(DistanceSquared(x1, y1, x2, y2));

    public static long Sqrt(long value)
    {
        if (value <= 0)
        {
            return 0;
        }
        long bit = 1L << ((63 - System.Numerics.BitOperations.LeadingZeroCount((ulong)value)) & ~1);
        long result = 0;
        while (bit != 0)
        {
            if (value >= result + bit)
            {
                value -= result + bit;
                result = (result >> 1) + bit;
            }
            else
            {
                result >>= 1;
            }
            bit >>= 2;
        }
        return result;
    }

    public static int Percent(int value, int percent) => (int)((long)value * percent / 100);
}
