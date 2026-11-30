// Finished code (Course 2, Lesson 1, Exercise 6): Shared/Download/GuardedDownload.cs.
// Logic, no Console: progress goes to a callback, as the scanner's ticks do. That one optional
// parameter is the only change from the shell.
using System.Security.Cryptography;

namespace LocalAgent.Shared.Download;

public enum DownloadOutcome { Cancelled, Completed, SizeMismatch, ChecksumMismatch, TargetExists, Failed }

public sealed class GuardedDownload(
    Uri source,
    string fileName,
    long? expectedBytes,            // null if the publisher gives no size
    string destinationFolder,       // the models folder inside the main folder
    string? expectedSha256 = null)  // null if the publisher gives no checksum
{
    // Why the last run failed, for the caller to show. Empty after Completed.
    public string LastError { get; private set; } = "";

    // The whole guarded flow. Consent runs first, inside this method, so no caller can skip it.
    // A file under the final name exists only when the result is Completed.
    public async Task<DownloadOutcome> RunAsync(HttpClient http, Func<bool> askConsent, CancellationToken cancel,
        Action<string>? progress = null)
    {
        // 1. Consent. No: nothing is written, not even the folder.
        if (!askConsent())
            return DownloadOutcome.Cancelled;

        var finalPath = Path.Combine(destinationFolder, fileName);
        var partPath = finalPath + ".part";

        // 2. The folder, only after the yes. 3. An existing file is never replaced silently.
        Directory.CreateDirectory(destinationFolder);
        if (File.Exists(finalPath))
        {
            LastError = $"{finalPath} already exists. Remove or rename it first; it was not replaced.";
            return DownloadOutcome.TargetExists;
        }

        // A .part file left by an interrupted run is deleted, and the download starts again. The
        // decision: resuming needs a server that supports ranges, and a check that the old part
        // came from the same file. Starting again is slower, but always correct.
        if (File.Exists(partPath))
            File.Delete(partPath);

        try
        {
            // 4. Stream to the .part file, with progress every 5 percent or every 100 MB.
            long written = 0;
            using (var response = await http.GetAsync(source, HttpCompletionOption.ResponseHeadersRead, cancel))
            {
                response.EnsureSuccessStatusCode();
                var total = expectedBytes ?? response.Content.Headers.ContentLength;

                await using var from = await response.Content.ReadAsStreamAsync(cancel);
                await using var to = new FileStream(partPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                var buffer = new byte[1 << 20];
                long nextReport = 0;
                int read;
                while ((read = await from.ReadAsync(buffer, cancel)) > 0)
                {
                    await to.WriteAsync(buffer.AsMemory(0, read), cancel);
                    written += read;
                    if (written >= nextReport)
                    {
                        progress?.Invoke(total is > 0 ? $"{written * 100 / total.Value}% ({written / 1_000_000} MB)" : $"{written / 1_000_000} MB");
                        nextReport = written + (total is > 0 ? Math.Max(total.Value / 20, 1) : 100_000_000);
                    }
                }
            }

            // 5. The size, then the checksum.
            if (expectedBytes is { } expected && written != expected)
            {
                File.Delete(partPath);
                LastError = $"Download incomplete: {written} of {expected} bytes. Nothing was kept.";
                return DownloadOutcome.SizeMismatch;
            }

            if (expectedSha256 is not null)
            {
                string actual;
                await using (var file = File.OpenRead(partPath))
                    actual = Convert.ToHexStringLower(await SHA256.HashDataAsync(file, cancel));
                if (!actual.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(partPath);
                    LastError = $"Checksum mismatch: expected {expectedSha256}, got {actual}. Nothing was kept.";
                    return DownloadOutcome.ChecksumMismatch;
                }
            }
            // No published checksum: the caller says so, and the user decides whether to trust the file.

            // 6. The rename. overwrite: false, so a file that appeared meanwhile is not replaced.
            File.Move(partPath, finalPath, overwrite: false);
            LastError = "";
            return DownloadOutcome.Completed;
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            TryDelete(partPath);
            return DownloadOutcome.Cancelled;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            // OperationCanceledException without a cancel: the HTTP client timed out.
            TryDelete(partPath);
            LastError = ex.Message;
            return DownloadOutcome.Failed;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Reported by the outcome already; a leftover .part is deleted on the next run.
        }
    }
}
