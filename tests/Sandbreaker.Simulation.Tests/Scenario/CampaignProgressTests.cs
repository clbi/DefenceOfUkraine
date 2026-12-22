using Sandbreaker.Simulation.Scenario;

namespace Sandbreaker.Simulation.Tests.Scenario;

public class CampaignProgressTests
{
    private static CampaignProgress Won(params int[] numbers) => new() { Faction = "sirocco", Won = numbers };

    [Fact]
    public void GroupsOpenOneAtATime()
    {
        Assert.Equal([1], Won().Available(Missions.Campaign));
        Assert.Equal([2, 3], Won(1).Available(Missions.Campaign));
        Assert.Equal([2], Won(1, 3).Available(Missions.Campaign));
        Assert.Equal([4, 5, 6], Won(1, 3, 2).Available(Missions.Campaign));
        Assert.Equal([4, 6], Won(1, 3, 2, 5).Available(Missions.Campaign));
        Assert.Equal([9], Won(1, 2, 3, 4, 5, 6, 8, 7).Available(Missions.Campaign));
        Assert.Empty(Won(1, 2, 3, 4, 5, 6, 7, 8, 9).Available(Missions.Campaign));
    }

    [Fact]
    public void AVictoryIsSavedWithItsBonus()
    {
        CampaignProgress progress = Won(1).WithVictory(3, 750);
        CampaignProgress loaded = CampaignProgress.Parse(progress.ToJson(), Missions.Campaign);
        Assert.Equal([1, 3], loaded.Won);
        Assert.Equal(750, loaded.BonusCredits);
        Assert.Equal(3, loaded.Step);
        Assert.Same(loaded, loaded.WithVictory(1, 9000));
    }

    [Theory]
    [InlineData("""{"faction":"sirocco","won":[9]}""")]
    [InlineData("""{"faction":"sirocco","won":[1,1]}""")]
    [InlineData("""{"faction":"nobody","won":[]}""")]
    [InlineData("""{"faction":"sirocco","won":[1],"bonusCredits":-5}""")]
    [InlineData("not json")]
    public void ADamagedFileIsRefused(string json) =>
        Assert.Throws<InvalidDataException>(() => CampaignProgress.Parse(json, Missions.Campaign));

    [Fact]
    public void AMissionIsFoundAgainByItsKey()
    {
        Mission mission = Missions.Campaign.Mission("korrath", 5, 6);
        Assert.Equal("korrath_05@6", mission.Key);
        Assert.Equal(2, mission.Left);
        Assert.Equal(mission.Def, Missions.Campaign.Mission(mission.Key).Def);
        Assert.Throws<InvalidDataException>(() => Missions.Campaign.Mission("korrath_05@7"));
        Assert.Throws<InvalidDataException>(() => Missions.Campaign.Mission("korrath_05"));
    }

    /// <summary>The first missions about Ukraine were rearranged after the campaign was first played.</summary>
    [Theory]
    [InlineData(new int[0], new int[0], 1)]
    [InlineData(new[] { 1 }, new[] { 1 }, 2)]
    [InlineData(new[] { 1, 3 }, new[] { 1, 2, 3 }, 4)]
    [InlineData(new[] { 1, 3, 2, 6, 4 }, new[] { 1, 2, 3, 6, 4 }, 5)]
    [InlineData(new[] { 1, 3, 2, 6, 4, 5, 8, 7, 9 }, new[] { 1, 2, 3, 6, 4, 5, 8, 7, 9 }, 0)]
    public void ACampaignFromBeforeTheRearrangementGoesOn(int[] saved, int[] expected, int next)
    {
        CampaignData ukraine = Missions.Ukraine.Campaign;
        string json = new CampaignProgress { Faction = "ukraine", Won = saved, BonusCredits = 750 }.ToJson();
        CampaignProgress loaded = CampaignProgress.Parse(json, ukraine);
        Assert.Equal(expected, loaded.Won);
        Assert.Equal(750, loaded.BonusCredits);
        Assert.Equal(next, loaded.Available(ukraine).FirstOrDefault());
        // Every mission already won can be started again.
        Assert.All(expected, number => Assert.Equal(number, ukraine.Mission(ukraine.Mission("ukraine", number, loaded.StepOf(number)).Key).Number));
    }

    [Fact]
    public void AnOrderThatWasNeverPossibleIsRefused() => Assert.Throws<InvalidDataException>(
        () => CampaignProgress.Parse("""{"faction":"ukraine","won":[1,4]}""", Missions.Ukraine.Campaign));
}
