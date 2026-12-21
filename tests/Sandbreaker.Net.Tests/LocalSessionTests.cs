namespace Sandbreaker.Net.Tests;

public class LocalSessionTests
{
    [Fact]
    public void HostPeerIsOne() => Assert.Equal(1, ITransport.HostPeer);
}
