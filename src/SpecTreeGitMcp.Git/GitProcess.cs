using System.Diagnostics;
using System.Text;

using SpecTreeGitMcp.Domain;

namespace SpecTreeGitMcp.Git;

public sealed class GitProcess
{
    private readonly string _exe;
    private readonly int _timeoutSeconds;
    private readonly int _maxOutputBytes;

    public GitProcess(string exe, int timeoutSeconds, int maxOutputBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exe);
        ArgumentOutOfRangeException.ThrowIfLessThan(timeoutSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxOutputBytes, 1024);
        _exe = exe;
        _timeoutSeconds = timeoutSeconds;
        _maxOutputBytes = maxOutputBytes;
    }

    public async Task<GitResult> RunAsync(string repoRoot, IReadOnlyList<string> args, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);
        ArgumentNullException.ThrowIfNull(args);

        var start = Stopwatch.GetTimestamp();
        var startInfo = new ProcessStartInfo
        {
            FileName = _exe,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("--no-pager");
        startInfo.ArgumentList.Add("-C");
        startInfo.ArgumentList.Add(repoRoot);
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        try
        {
            process.Start();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or FileNotFoundException)
        {
            return new GitResult(false, -1, string.Empty, $"failed to start '{_exe}': {ex.Message}", ElapsedMs(start));
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_timeoutSeconds));

        var stdoutTask = ReadBoundedAsync(process.StandardOutput, cancellationToken);
        var stderrTask = ReadBoundedAsync(process.StandardError, cancellationToken);

        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // already exited between timeout and kill
            }

            var timedOutOut = await stdoutTask.ConfigureAwait(false);
            var timedOutErr = await stderrTask.ConfigureAwait(false);
            return new GitResult(false, -1, timedOutOut, $"{timedOutErr} [timed out after {_timeoutSeconds}s]", ElapsedMs(start));
        }

        var stdout = await stdoutTask.ConfigureAwait(false);
        var stderr = await stderrTask.ConfigureAwait(false);
        return new GitResult(process.ExitCode == 0, process.ExitCode, stdout, stderr, ElapsedMs(start));
    }

    private async Task<string> ReadBoundedAsync(StreamReader reader, CancellationToken cancellationToken)
    {
        var builder = new StringBuilder();
        var buffer = new char[4096];
        while (builder.Length < _maxOutputBytes)
        {
            var count = await reader.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, _maxOutputBytes - builder.Length)), cancellationToken).ConfigureAwait(false);
            if (count == 0)
            {
                break;
            }

            builder.Append(buffer, 0, count);
        }

        return builder.ToString();
    }

    private static long ElapsedMs(long start) => Stopwatch.GetElapsedTime(start).Milliseconds;
}