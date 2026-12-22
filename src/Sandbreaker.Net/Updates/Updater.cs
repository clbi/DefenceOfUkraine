using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace Sandbreaker.Net;

public enum UpdateState
{
    /// <summary>Nothing to tell: no newer version is known, or it could not be fetched.</summary>
    None,
    Downloading,

    /// <summary>Downloaded and checked. <see cref="Updater.Install"/> puts it in place.</summary>
    Ready,

    /// <summary>There is a newer version, but the game may not change files in its own folder.</summary>
    Blocked,
}

/// <summary>
/// Fetches the newest version of the game in the background and puts it in place of the running one.
/// The game reads its pictures and sounds from its own program file as it goes, so the file may only
/// be replaced when the game is about to exit, and never while another window of it is open.
/// </summary>
/// <param name="releases">Address of the published versions, ending with a slash. Redirects are followed.</param>
/// <param name="current">The version that is running.</param>
/// <param name="program">Path of the program file that is running.</param>
/// <param name="folder">Where downloads are kept. Only used for that.</param>
public sealed class Updater(
    Uri releases, Version current, string program, string folder, Action<string>? log = null, HttpMessageHandler? network = null)
    : IDisposable
{
    private const int DownloadAttempts = 5;

    // How long a connection may be silent before it is given up.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly HttpClient _http = new(network ?? new SocketsHttpHandler())
    {
        Timeout = Patience,
        MaxResponseContentBufferSize = 64 * 1024,
    };

    private readonly Lock _lock = new();
    private CancellationTokenSource? _stop;
    private Task _work = Task.CompletedTask;
    private FileStream? _running;
    private long _lastCheck;
    private long _received;
    private volatile Release? _release;
    private volatile UpdateState _state;

    /// <summary>Time that has to pass before <see cref="Resume"/> asks for a newer version again.</summary>
    public TimeSpan CheckInterval { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>Time between attempts when a download breaks.</summary>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(3);

    public UpdateState State => _state;

    /// <summary>The newer version, when <see cref="State"/> says that there is one.</summary>
    public Version? Newer => _release?.Version;

    public int Percent => _release is { } release ? (int)(Interlocked.Read(ref _received) * 100 / release.Size) : 0;

    /// <summary>True while it is looking for or fetching a newer version.</summary>
    public bool IsWorking
    {
        get
        {
            lock (_lock)
            {
                return !_work.IsCompleted;
            }
        }
    }

    private string OldProgram => program + ".old";
    private string LockFile => Path.Combine(folder, "running.lock");
    private string NextProgram => Path.Combine(folder, "next");

    /// <summary>
    /// Tells other windows that this one is running, and removes what the last update left. Call once.
    /// </summary>
    public void Start()
    {
        try
        {
            Directory.CreateDirectory(folder);
            _running = new FileStream(LockFile, FileMode.OpenOrCreate, FileAccess.Read, FileShare.Read);
            File.Delete(OldProgram);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Right after an update, the old program may still be closing. The next start removes it.
            log?.Invoke($"Update: {error.Message}");
        }
    }

    /// <summary>Looks for a newer version, or continues the download. Cheap to call often.</summary>
    public void Resume()
    {
        lock (_lock)
        {
            bool isRunning = _stop is { IsCancellationRequested: false } && !_work.IsCompleted;
            bool isTooSoon = _state != UpdateState.Downloading && _lastCheck != 0
                && Environment.TickCount64 - _lastCheck < CheckInterval.TotalMilliseconds;
            if (_running is null || _state == UpdateState.Ready || isRunning || isTooSoon)
            {
                return;
            }
            _stop?.Dispose();
            _stop = new CancellationTokenSource();
            Task previous = _work;
            CancellationToken stop = _stop.Token;
            _work = Task.Run(() => WorkAsync(previous, stop));
        }
    }

    /// <summary>Leaves the network alone, for example during a match. What has arrived is kept.</summary>
    public void Pause()
    {
        lock (_lock)
        {
            _stop?.Cancel();
        }
    }

    /// <summary>
    /// Replaces the program file. The game must exit right after. Returns false, with everything as it
    /// was, when nothing is ready, another window of the game is open or the files cannot be changed.
    /// </summary>
    public bool Install()
    {
        if (_state != UpdateState.Ready || _release is not { } release)
        {
            return false;
        }
        try
        {
            _running?.Dispose();
            _running = null;
            using var alone = new FileStream(LockFile, FileMode.OpenOrCreate, FileAccess.Read, FileShare.None);
            // The download may be on another disk. Get it next to the program first, since that can take
            // time and fail, and then only change names.
            string next = program + ".new";
            File.Move(NextProgram, next, overwrite: true);
            File.Move(program, OldProgram, overwrite: true);
            try
            {
                File.Move(next, program);
            }
            catch
            {
                File.Move(OldProgram, program);
                throw;
            }
            _state = UpdateState.None;
            File.Delete(DownloadPath(release));
            log?.Invoke($"Update: installed {release.Version}");
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log?.Invoke($"Update: not installed, {error.Message}");
            return false;
        }
    }

    public void Dispose()
    {
        Pause();
        _running?.Dispose();
        _http.Dispose();
    }

    private string DownloadPath(Release release) => Path.Combine(folder, $"{release.Version}.zip");

    private async Task WorkAsync(Task previous, CancellationToken stop)
    {
        await previous.ConfigureAwait(false);
        try
        {
            string json = await _http.GetStringAsync(new Uri(releases, $"latest/download/{Release.FileName}"), stop)
                .ConfigureAwait(false);
            _lastCheck = Environment.TickCount64;
            var release = Release.Parse(json);
            if (release.Version <= current)
            {
                _state = UpdateState.None;
                return;
            }
            _release = release;
            if (!CanReplaceProgram())
            {
                _state = UpdateState.Blocked;
                return;
            }
            Interlocked.Exchange(ref _received, 0);
            _state = UpdateState.Downloading;
            await FetchAsync(release, stop).ConfigureAwait(false);
            _state = UpdateState.Ready;
            log?.Invoke($"Update: {release.Version} is ready");
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // Paused. The state stays, so that Resume continues at once.
        }
        catch (Exception error) when (error is HttpRequestException or IOException or InvalidDataException
            or UnauthorizedAccessException or OperationCanceledException or ObjectDisposedException)
        {
            // Without a network the game is played as it is.
            _lastCheck = Environment.TickCount64;
            _state = UpdateState.None;
            log?.Invoke($"Update: {error.Message}");
        }
    }

    private bool CanReplaceProgram()
    {
        try
        {
            string probe = program + ".new";
            File.Create(probe).Dispose();
            File.Delete(probe);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Downloads, checks and unpacks a version.</summary>
    private async Task FetchAsync(Release release, CancellationToken stop)
    {
        string path = DownloadPath(release);
        foreach (string other in Directory.EnumerateFiles(folder, "*.zip").Where(file => file != path).ToList())
        {
            File.Delete(other);
        }
        // Nobody else may open the file until it is unpacked, so what was checked is what is used.
        await using var file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                await DownloadAsync(release, file, stop).ConfigureAwait(false);
                break;
            }
            catch (Exception error) when (attempt < DownloadAttempts && !stop.IsCancellationRequested
                && error is HttpRequestException or IOException or OperationCanceledException)
            {
                log?.Invoke($"Update: trying again, {error.Message}");
                await Task.Delay(RetryDelay, stop).ConfigureAwait(false);
            }
        }

        file.Position = 0;
        byte[] checksum = await SHA256.HashDataAsync(file, stop).ConfigureAwait(false);
        if (!checksum.AsSpan().SequenceEqual(Convert.FromHexString(release.Sha256)))
        {
            file.SetLength(0);
            throw new InvalidDataException("The download does not match its checksum.");
        }
        file.Position = 0;
        using var zip = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: true);
        if (zip.Entries.Count != 1)
        {
            throw new InvalidDataException("The download should contain the program and nothing else.");
        }
        await zip.Entries[0].ExtractToFileAsync(NextProgram, overwrite: true, stop).ConfigureAwait(false);
    }

    /// <summary>Fetches what is missing at the end of the file.</summary>
    private async Task DownloadAsync(Release release, FileStream file, CancellationToken stop)
    {
        if (file.Length > release.Size)
        {
            file.SetLength(0);
        }
        Interlocked.Exchange(ref _received, file.Length);
        if (file.Length == release.Size)
        {
            return;
        }
        using var request = new HttpRequestMessage(
            HttpMethod.Get, new Uri(releases, $"download/v{release.Version}/{release.File}"));
        if (file.Length > 0)
        {
            request.Headers.Range = new RangeHeaderValue(file.Length, null);
        }
        using HttpResponseMessage response = await _http.SendAsync(
            request, HttpCompletionOption.ResponseHeadersRead, stop).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != HttpStatusCode.PartialContent || response.Content.Headers.ContentRange?.From != file.Length)
        {
            file.SetLength(0);
        }
        file.Position = file.Length;
        await using Stream content = await response.Content.ReadAsStreamAsync(stop).ConfigureAwait(false);
        byte[] buffer = new byte[256 * 1024];
        while (file.Length < release.Size)
        {
            using var patience = CancellationTokenSource.CreateLinkedTokenSource(stop);
            patience.CancelAfter(Patience);
            int count = await content.ReadAsync(buffer, patience.Token).ConfigureAwait(false);
            if (count == 0)
            {
                throw new IOException("The connection was closed too early.");
            }
            await file.WriteAsync(buffer.AsMemory(0, count), stop).ConfigureAwait(false);
            Interlocked.Exchange(ref _received, Math.Min(file.Length, release.Size));
        }
        if (file.Length != release.Size)
        {
            file.SetLength(0);
            throw new InvalidDataException("The download has the wrong size.");
        }
    }
}
