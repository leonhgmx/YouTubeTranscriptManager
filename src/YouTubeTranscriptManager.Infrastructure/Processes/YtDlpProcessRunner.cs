using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using YouTubeTranscriptManager.Application.Common;
using YouTubeTranscriptManager.Infrastructure.Configuration;

namespace YouTubeTranscriptManager.Infrastructure.Processes;

/// <summary>
/// The one place in this codebase that spawns a yt-dlp process. Every rule from
/// docs/security.md about running an external tool safely lives here: arguments are
/// passed individually via <see cref="ProcessStartInfo.ArgumentList"/> (never a
/// concatenated command line, never a shell), execution is bounded by a configurable
/// timeout that kills the whole process tree, caller cancellation does the same, and a
/// semaphore caps how many yt-dlp processes can run at once. Nothing above this class
/// (callers in Subtitles/) needs to know any of that — they just get a
/// <see cref="ProcessExecutionResult"/> or a typed exception.
/// </summary>
public sealed class YtDlpProcessRunner : IDisposable
{
    private readonly IOptions<YtDlpOptions> _options;
    private readonly ILogger<YtDlpProcessRunner> _logger;
    private readonly SemaphoreSlim _concurrencyLimiter;

    public YtDlpProcessRunner(IOptions<YtDlpOptions> options, ILogger<YtDlpProcessRunner> logger)
    {
        _options = options;
        _logger = logger;
        _concurrencyLimiter = new SemaphoreSlim(Math.Max(1, options.Value.MaxConcurrentProcesses));
    }

    public async Task<ProcessExecutionResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        await _concurrencyLimiter.WaitAsync(cancellationToken);
        try
        {
            return await ExecuteAsync(arguments, cancellationToken);
        }
        finally
        {
            _concurrencyLimiter.Release();
        }
    }

    private async Task<ProcessExecutionResult> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _options.Value.ExecutablePath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };
        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(_options.Value.TimeoutSeconds));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        if (!process.Start())
        {
            throw new ExternalProviderException("No se pudo iniciar el proceso de yt-dlp.");
        }

        var standardOutputTask = process.StandardOutput.ReadToEndAsync(linkedCts.Token);
        var standardErrorTask = process.StandardError.ReadToEndAsync(linkedCts.Token);

        try
        {
            await process.WaitForExitAsync(linkedCts.Token);
        }
        catch (OperationCanceledException)
        {
            KillProcessTree(process);

            if (timeoutCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                throw new ExternalProviderTimeoutException(
                    $"yt-dlp no finalizó dentro de los {_options.Value.TimeoutSeconds}s configurados.");
            }

            throw;
        }

        var standardOutput = await standardOutputTask;
        var standardError = await standardErrorTask;
        return new ProcessExecutionResult(process.ExitCode, standardOutput, standardError);
    }

    private void KillProcessTree(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex)
        {
            // Best-effort: the process may have exited between the check and the kill.
            // Failing to kill an already-dying process is not itself an error worth propagating.
            _logger.LogWarning(ex, "No se pudo terminar el árbol de procesos de yt-dlp tras timeout/cancelación.");
        }
    }

    public void Dispose() => _concurrencyLimiter.Dispose();
}
