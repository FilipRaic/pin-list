using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace PinList;

/// <summary>Downloads the installer of a new version and makes sure it's the file that was released.</summary>
public static class UpdateDownload
{
    /// <summary>A download fails when nothing arrives for this long.</summary>
    static readonly TimeSpan StallLimit = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Saves <paramref name="url"/> as <paramref name="path"/> (making its folder) and returns that path. Throws when
    /// the download fails, stops arriving (TimeoutException) or isn't the released file (InvalidDataException). Then,
    /// and when it's cancelled, no file is left behind.
    /// </summary>
    /// <param name="sha256">The checksum the file must have (hex).</param>
    /// <param name="progress">Gets how much has arrived, from 0 to 1, if the server says how big the file is.</param>
    /// <param name="stall">Replaces <see cref="StallLimit"/> in tests.</param>
    public static async Task<string> Get(HttpClient http, string url, string sha256, string path, IProgress<double>? progress,
                                         CancellationToken ct, TimeSpan? stall = null)
    {
        var limit = stall ?? StallLimit;
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            stop.CancelAfter(limit);
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, stop.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var actual = await Save(response.Content, path, progress, () => stop.CancelAfter(limit), stop.Token).ConfigureAwait(false);
            if (!actual.Equals(sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"The downloaded file isn't the released one (SHA-256 {actual}, expected {sha256}).");
            return path;
        }
        catch (Exception ex)
        {
            File.Delete(path); // does nothing when there is no file yet
            if (ex is OperationCanceledException && !ct.IsCancellationRequested)
                throw new TimeoutException("The download stopped arriving.", ex);
            throw;
        }
    }

    /// <summary>Writes the content to the file and returns its SHA-256 (hex).</summary>
    static async Task<string> Save(HttpContent content, string path, IProgress<double>? progress, Action arrived, CancellationToken ct)
    {
        long? size = content.Headers.ContentLength;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using var source = await content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        await using var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);

        var buffer = new byte[128 * 1024];
        long saved = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
        {
            arrived();
            hash.AppendData(buffer, 0, read);
            await file.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
            saved += read;
            if (size > 0) progress?.Report((double)saved / size.Value);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }
}
