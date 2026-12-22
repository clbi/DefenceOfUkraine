using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Tests;

public class SidesTests
{
    private static GameData Ukraine { get; } =
        GameData.LoadFromDirectory(Path.Combine(TestWorld.GameDirectory, "data/ukraine/balance"));

    private static MatchSettings Settings(params int[] factions)
    {
        MatchSettings settings = TestWorld.Settings(factions.Length);
        for (int seat = 0; seat < factions.Length; seat++)
        {
            settings.Seats[seat].Faction = factions[seat];
        }
        return settings;
    }

    [Theory]
    [InlineData(new[] { 0, 1, 0, 1 }, new[] { 0, 2, 1, 3 })]
    [InlineData(new[] { 1, 1, 0, 0 }, new[] { 2, 3, 0, 1 })]
    [InlineData(new[] { 1, 0 }, new[] { 2, 1 })]
    public void AlliesStandOnTheirOwnSide(int[] factions, int[] positions)
    {
        MatchSettings settings = Settings(factions);
        Sides.Arrange(settings, TestWorld.FlatMap(), Ukraine);
        Assert.Equal(positions.Order(), settings.Seats.Take(factions.Length).Select(seat => seat.StartPosition).Order());
        Assert.All(settings.Seats.Take(factions.Length), seat => Assert.Equal((seat.Faction, seat.Faction), (seat.Team, seat.StartPosition / 2)));
        Assert.Equal([0, 1, 2, 3], settings.Seats.Select(seat => seat.StartPosition).Order());

        byte[] before = settings.ToBytes();
        Sides.Arrange(settings, TestWorld.FlatMap(), Ukraine);
        Assert.Equal(before, settings.ToBytes());
    }

    [Fact]
    public void ThreeOnOneSideIsTooMany()
    {
        MatchSettings settings = Settings(0, 0, 0, 1);
        Sides.Arrange(settings, TestWorld.FlatMap(), Ukraine);
        Assert.True(Sides.IsAnyTooLarge(settings, Ukraine.Rules.Teams));
        Assert.Equal([0, 1, 2, 3], settings.Seats.Select(seat => seat.StartPosition).Order());
        settings.Seats[2].Controller = Controller.Empty;
        Assert.False(Sides.IsAnyTooLarge(settings, Ukraine.Rules.Teams));
    }

    [Fact]
    public void SandbreakerIsLeftAlone()
    {
        MatchSettings settings = Settings(0, 0, 1, 2);
        byte[] before = settings.ToBytes();
        Sides.Arrange(settings, TestWorld.FlatMap(), TestWorld.Data);
        Assert.Equal(before, settings.ToBytes());
    }
}
