namespace Sandbreaker.Net.Tests;

public class DiscoveryTests
{
    [Fact]
    public void HostIsFoundAndForgotten()
    {
        const int port = 47699;
        GameContext context = TestTable.Context();
        using var browser = new LanBrowser(context, port);
        var game = new LanGame("Claire", "big", 1, 3, context.Version, context.Game);
        using (var announcer = new LanAnnouncer(5000, port))
        {
            Assert.True(announcer.IsVisible);
            for (int i = 0; i < 100 && browser.Games.Count == 0; i++)
            {
                browser.Update(0.1);
                announcer.Update(game);
                Thread.Sleep(5);
            }
            FoundGame found = Assert.Single(browser.Games);
            Assert.Equal((5000, game, true), (found.Port, found.Game, found.VersionMatches));
        }
        for (int i = 0; i < 50; i++)
        {
            browser.Update(0.1);
        }
        Assert.Empty(browser.Games);
    }

    [Fact]
    public void OtherPacketsAreIgnored()
    {
        Assert.False(LanProtocol.IsQuery([1, 2, 3]));
        Assert.False(LanProtocol.TryReadReply([1, 2, 3], out _, out _, out _));
        Assert.False(LanProtocol.TryReadReply(LanProtocol.Query, out _, out _, out _));
    }
}
