using System.Net;
using System.Security.Cryptography;
using PinList;
using PinList.Tests.Sync;
using Xunit;

namespace PinList.Tests;

/// <summary>Downloading the installer of a new version, and refusing a file that isn't the released one.</summary>
public sealed class UpdateDownloadTests : IDisposable
{
    const string Url = "https://github.com/FilipRaic/pin-list/releases/download/v2.3.0/PinList-Setup.exe";
    static readonly byte[] Setup = Enumerable.Range(0, 300_000).Select(i => (byte)(i * 7)).ToArray();
    static readonly string Sha = Convert.ToHexString(SHA256.HashData(Setup)).ToLowerInvariant();

    readonly string _dir = Path.Combine(Path.GetTempPath(), "PinListTests", Guid.NewGuid().ToString("N"));
    readonly FakeHttp _http = new();
    string Target => Path.Combine(_dir, "sub", "PinList-Setup-2.3.0.exe");

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    /// <summary>Records on the calling thread (Progress&lt;T&gt; would report later, on another one).</summary>
    sealed class Recorder : IProgress<double>
    {
        public readonly List<double> Values = new();
        public void Report(double value) => Values.Add(value);
    }

    /// <summary>A download that sends some bytes and then nothing more, until it's cancelled.</summary>
    sealed class StalledStream : Stream
    {
        bool _sent;
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            if (_sent) await Task.Delay(Timeout.Infinite, ct);
            _sent = true;
            buffer.Span[..10].Clear();
            return 10;
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    void Answer(HttpContent content) =>
        _http.Answers.Enqueue(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = content });

    Task<string> Get(string? sha = null, IProgress<double>? progress = null, CancellationToken ct = default) =>
        UpdateDownload.Get(new HttpClient(_http), Url, sha ?? Sha, Target, progress, ct);

    [Fact]
    public async Task The_file_is_saved_when_its_checksum_matches()
    {
        Answer(new ByteArrayContent(Setup));
        Assert.Equal(Target, await Get());
        Assert.Equal(Setup, File.ReadAllBytes(Target)); // its folder was made too
        Assert.Equal(Url, _http.Url(0));
    }

    [Fact]
    public async Task An_older_download_is_replaced()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Target)!);
        File.WriteAllBytes(Target, new byte[400_000]);
        Answer(new ByteArrayContent(Setup));
        await Get(Sha.ToUpperInvariant());
        Assert.Equal(Setup, File.ReadAllBytes(Target));
    }

    [Fact]
    public async Task Another_file_than_the_released_one_is_refused_and_deleted()
    {
        Answer(new ByteArrayContent(Setup));
        await Assert.ThrowsAsync<InvalidDataException>(() => Get(new string('0', 64)));
        Assert.False(File.Exists(Target));
    }

    [Fact]
    public async Task Progress_goes_up_to_the_whole_file()
    {
        Answer(new ByteArrayContent(Setup));
        var progress = new Recorder();
        await Get(progress: progress);
        Assert.True(progress.Values.Count > 1);
        Assert.Equal(progress.Values.Order(), progress.Values);
        Assert.Equal(1.0, progress.Values[^1]);
    }

    [Fact]
    public async Task A_download_of_unknown_size_reports_no_progress()
    {
        Answer(new StreamContent(new UnknownLength(Setup)));
        var progress = new Recorder();
        await Get(progress: progress);
        Assert.Empty(progress.Values);
        Assert.Equal(Setup, File.ReadAllBytes(Target));
    }

    /// <summary>A stream that can't say how long it is, so the answer has no Content-Length.</summary>
    sealed class UnknownLength(byte[] data) : MemoryStream(data)
    {
        public override bool CanSeek => false;
    }

    [Fact]
    public async Task An_error_from_the_server_is_not_saved()
    {
        _http.Answer(HttpStatusCode.NotFound, "Not Found");
        await Assert.ThrowsAsync<HttpRequestException>(() => Get());
        Assert.False(File.Exists(Target));
    }

    [Fact]
    public async Task Cancelling_stops_the_download_and_deletes_what_was_saved()
    {
        Answer(new StreamContent(new StalledStream()));
        using var cancel = new CancellationTokenSource();
        var get = Get(ct: cancel.Token);
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => get);
        Assert.False(File.Exists(Target));
    }

    [Fact]
    public async Task A_download_that_stops_arriving_fails_instead_of_waiting_forever()
    {
        Answer(new StreamContent(new StalledStream()));
        await Assert.ThrowsAsync<TimeoutException>(() => UpdateDownload.Get(new HttpClient(_http), Url, Sha, Target,
            null, CancellationToken.None, TimeSpan.FromMilliseconds(50)));
        Assert.False(File.Exists(Target));
    }
}
