using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace Sandbreaker.Net.Tests;

public sealed class UpdaterTests : IDisposable
{
    private static readonly byte[] NewProgram = [.. Enumerable.Range(0, 900_000).Select(i => (byte)(i * 7919 >> 3))];

    private readonly string _root = Directory.CreateTempSubdirectory("update").FullName;
    private readonly FakeReleases _releases = new("0.1.8", Zip(("Sandbreaker.exe", NewProgram)));
    private readonly List<Updater> _updaters = [];

    private string Program => Path.Combine(_root, "game", "Sandbreaker.exe");
    private string Downloads => Path.Combine(_root, "updates");

    public UpdaterTests()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Program)!);
        File.WriteAllText(Program, "old");
    }

    public void Dispose()
    {
        _updaters.ForEach(updater => updater.Dispose());
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ReplacesTheProgramWithTheNewerVersion()
    {
        Updater updater = Open();
        Run(updater);

        Assert.Equal(UpdateState.Ready, updater.State);
        Assert.Equal(new Version(0, 1, 8), updater.Newer);
        Assert.Equal(100, updater.Percent);
        Assert.Equal("old", File.ReadAllText(Program));

        Assert.True(updater.Install());
        Assert.Equal(NewProgram, File.ReadAllBytes(Program));
        Assert.Empty(Directory.GetFiles(Downloads, "*.zip"));

        Open("0.1.8");
        Assert.Equal([Program], Directory.GetFiles(Path.GetDirectoryName(Program)!));
    }

    [Theory]
    [InlineData("0.1.8")]
    [InlineData("0.1.10")]
    public void LeavesTheSameAndNewerVersionsAlone(string current)
    {
        Updater updater = Open(current);
        Run(updater);
        Assert.Equal(UpdateState.None, updater.State);
        Assert.Equal(0, _releases.Downloads);
        Assert.False(updater.Install());
    }

    [Fact]
    public void RefusesADownloadThatDoesNotMatchItsChecksum()
    {
        _releases.Sha256 = new string('0', 64);
        Updater updater = Open();
        Run(updater);
        Assert.Equal(UpdateState.None, updater.State);
        Assert.False(updater.Install());
        Assert.Equal("old", File.ReadAllText(Program));
    }

    [Fact]
    public void RefusesADownloadWithMoreThanTheProgram()
    {
        _releases.File = Zip(("Sandbreaker.exe", NewProgram), ("../other.dll", [1]));
        Updater updater = Open();
        Run(updater);
        Assert.Equal(UpdateState.None, updater.State);
        Assert.Equal("old", File.ReadAllText(Program));
    }

    [Theory]
    [InlineData("""{"version":"0.1.8","file":"../a.zip","size":5,"sha256":"HASH"}""")]
    [InlineData("""{"version":"0.1.8","file":"","size":5,"sha256":"HASH"}""")]
    [InlineData("""{"version":"0.1.8","file":"a.zip","size":0,"sha256":"HASH"}""")]
    [InlineData("""{"version":"0.1.8","file":"a.zip","size":5,"sha256":"12"}""")]
    [InlineData("""{"version":"new","file":"a.zip","size":5,"sha256":"HASH"}""")]
    [InlineData("""{"file":"a.zip","size":5,"sha256":"HASH"}""")]
    [InlineData("null")]
    [InlineData("<html>")]
    public void RefusesADescriptionThatCannotBeRight(string json) =>
        Assert.Throws<InvalidDataException>(() => Release.Parse(json.Replace("HASH", new string('a', 64))));

    [Fact]
    public void ContinuesABrokenDownload()
    {
        _releases.BreakAfter = 100_000;
        Updater updater = Open();
        Run(updater);
        Assert.Equal(UpdateState.Ready, updater.State);
        Assert.Equal(2, _releases.Downloads);
        Assert.Equal(100_000, _releases.LastFrom);
    }

    [Fact]
    public void ContinuesAfterAPause()
    {
        _releases.StallAfter = 100_000;
        Updater updater = Open();
        updater.Resume();
        Wait(() => updater.Percent > 0);
        updater.Pause();
        Wait(() => !updater.IsWorking);
        Assert.Equal(UpdateState.Downloading, updater.State);

        Run(updater);
        Assert.Equal(UpdateState.Ready, updater.State);
        Assert.Equal(100_000, _releases.LastFrom);
        Assert.True(updater.Install());
        Assert.Equal(NewProgram, File.ReadAllBytes(Program));
    }

    [Fact]
    public void UsesAFinishedDownloadFromLastTime()
    {
        Updater first = Open();
        Run(first);
        first.Dispose();

        Updater second = Open();
        Run(second);
        Assert.Equal(UpdateState.Ready, second.State);
        Assert.Equal(1, _releases.Downloads);
    }

    [Fact]
    public void WaitsUntilTheLastWindowCloses()
    {
        Updater first = Open();
        Updater second = Open();
        Run(first);
        Assert.False(first.Install());
        Assert.Equal("old", File.ReadAllText(Program));
        first.Dispose();

        Run(second);
        Assert.True(second.Install());
        Assert.Equal(NewProgram, File.ReadAllBytes(Program));
    }

    [Fact]
    public void WithoutANetworkNothingHappens()
    {
        _releases.IsDown = true;
        Updater updater = Open();
        Run(updater);
        Assert.Equal(UpdateState.None, updater.State);

        // It does not ask again at once.
        _releases.IsDown = false;
        Run(updater);
        Assert.Equal(UpdateState.None, updater.State);
    }

    private Updater Open(string current = "0.1.7")
    {
        var updater = new Updater(new Uri("https://example.test/releases/"), Version.Parse(current), Program, Downloads,
            network: _releases)
        {
            RetryDelay = TimeSpan.Zero,
        };
        updater.Start();
        _updaters.Add(updater);
        return updater;
    }

    private static void Run(Updater updater)
    {
        updater.Resume();
        Wait(() => !updater.IsWorking);
    }

    private static void Wait(Func<bool> condition)
    {
        var time = Stopwatch.StartNew();
        while (!condition())
        {
            Assert.True(time.Elapsed < TimeSpan.FromSeconds(20), "It took too long.");
            Thread.Sleep(5);
        }
    }

    private static byte[] Zip(params (string Name, byte[] Content)[] files)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            foreach ((string name, byte[] content) in files)
            {
                using Stream entry = zip.CreateEntry(name, CompressionLevel.NoCompression).Open();
                entry.Write(content);
            }
        }
        return stream.ToArray();
    }

    /// <summary>Answers like the releases of a repository on GitHub.</summary>
    private sealed class FakeReleases(string version, byte[] file) : HttpMessageHandler
    {
        public byte[] File { get; set; } = file;
        public string? Sha256 { get; set; }
        public bool IsDown { get; set; }

        /// <summary>The next download breaks, or falls silent, after this many bytes.</summary>
        public int? BreakAfter { get; set; }
        public int? StallAfter { get; set; }

        public int Downloads { get; private set; }
        public long LastFrom { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (IsDown)
            {
                throw new HttpRequestException("No network.");
            }
            var response = new HttpResponseMessage(HttpStatusCode.OK);
            if (request.RequestUri!.AbsolutePath == "/releases/latest/download/latest.json")
            {
                string sha256 = Sha256 ?? Convert.ToHexString(SHA256.HashData(File));
                response.Content = new StringContent(
                    JsonSerializer.Serialize(new { version, file = "game.zip", size = File.Length, sha256 }));
                return Task.FromResult(response);
            }
            Assert.Equal($"/releases/download/v{version}/game.zip", request.RequestUri.AbsolutePath);
            Downloads++;
            LastFrom = request.Headers.Range?.Ranges.Single().From ?? 0;
            int end = BreakAfter ?? StallAfter ?? File.Length;
            response.Content = new StreamContent(new Part(File[(int)LastFrom..end], stalls: StallAfter is not null));
            (BreakAfter, StallAfter) = (null, null);
            if (LastFrom > 0)
            {
                response.StatusCode = HttpStatusCode.PartialContent;
                response.Content.Headers.ContentRange = new ContentRangeHeaderValue(LastFrom, File.Length - 1, File.Length);
            }
            return Task.FromResult(response);
        }

        protected override void Dispose(bool disposing)
        {
            // Shared by all updaters of a test.
        }
    }

    private sealed class Part(byte[] content, bool stalls) : MemoryStream(content)
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            int count = Read(buffer.Span);
            if (count == 0 && stalls)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            return count;
        }
    }
}
