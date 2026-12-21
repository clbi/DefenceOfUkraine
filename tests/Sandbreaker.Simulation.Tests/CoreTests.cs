using Sandbreaker.Simulation.Core;

namespace Sandbreaker.Simulation.Tests;

public class CoreTests
{
    [Fact]
    public void SineTableMatchesRealSine()
    {
        for (int angle = 0; angle < 1024; angle++)
        {
            Assert.InRange(WorldMath.Sin(angle) - Math.Sin(angle * Math.Tau / 1024) * 1024, -1.5, 1.5);
        }
    }

    [Fact]
    public void AngleOfMatchesAtan2()
    {
        for (int angle = 0; angle < 1024; angle++)
        {
            int x = (int)(Math.Cos(angle * Math.Tau / 1024) * 50000), y = (int)(Math.Sin(angle * Math.Tau / 1024) * 50000);
            Assert.InRange(WorldMath.AngleDelta(angle, WorldMath.AngleOf(x, y)), -2, 2);
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(15, 3)]
    [InlineData(16, 4)]
    [InlineData(1L << 40, 1L << 20)]
    public void SqrtRoundsDown(long value, long expected) => Assert.Equal(expected, WorldMath.Sqrt(value));

    [Fact]
    public void RandomStaysInRangeAndRepeats()
    {
        var a = new DeterministicRandom(7);
        var b = new DeterministicRandom(7);
        for (int i = 0; i < 1000; i++)
        {
            int value = a.Range(3, 9);
            Assert.InRange(value, 3, 9);
            Assert.Equal(value, b.Range(3, 9));
        }
    }

    [Fact]
    public void SaveAndLoadGiveTheSameChecksum()
    {
        Simulation sim = TestWorld.Create();
        sim.Run(50);
        Simulation copy = Simulation.Load(sim.Data, sim.Map, sim.Settings, sim.Save());
        Assert.Equal(sim.Checksum(), copy.Checksum());
        Assert.Equal(sim.Dump(), copy.Dump());
    }

    [Fact]
    public void BrokenSaveIsRejected()
    {
        Simulation sim = TestWorld.Create();
        byte[] saved = sim.Save();
        Assert.Throws<InvalidDataException>(() => Simulation.Load(sim.Data, sim.Map, sim.Settings, saved[..(saved.Length / 2)]));
    }
}
