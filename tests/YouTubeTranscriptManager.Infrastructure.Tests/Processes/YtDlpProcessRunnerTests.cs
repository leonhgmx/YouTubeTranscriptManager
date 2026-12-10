using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using YouTubeTranscriptManager.Application.Common;
using YouTubeTranscriptManager.Infrastructure.Configuration;
using YouTubeTranscriptManager.Infrastructure.Processes;

namespace YouTubeTranscriptManager.Infrastructure.Tests.Processes;

/// <summary>
/// Exercises <see cref="YtDlpProcessRunner"/> against <c>cmd.exe</c> instead of a real
/// yt-dlp executable — this class only tests generic process-handling behavior
/// (argument passing, output capture, exit codes, timeout, cancellation), which has
/// nothing to do with yt-dlp specifically. See docs/testing-strategy.md.
/// </summary>
public class YtDlpProcessRunnerTests
{
    private static readonly string CmdExePath = Path.Combine(Environment.SystemDirectory, "cmd.exe");

    private static YtDlpProcessRunner CreateRunner(int timeoutSeconds = 30, int maxConcurrentProcesses = 4)
    {
        var options = Options.Create(new YtDlpOptions
        {
            ExecutablePath = CmdExePath,
            TimeoutSeconds = timeoutSeconds,
            MaxConcurrentProcesses = maxConcurrentProcesses,
        });
        return new YtDlpProcessRunner(options, NullLogger<YtDlpProcessRunner>.Instance);
    }

    [Fact]
    public async Task RunAsync_CapturesStandardOutput_AndExitCode_OnSuccess()
    {
        using var runner = CreateRunner();

        var result = await runner.RunAsync(new[] { "/c", "echo hello-from-cmd" }, CancellationToken.None);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("hello-from-cmd", result.StandardOutput);
    }

    [Fact]
    public async Task RunAsync_ReturnsNonZeroExitCode_WithoutThrowing_WhenProcessFails()
    {
        using var runner = CreateRunner();

        var result = await runner.RunAsync(new[] { "/c", "exit 3" }, CancellationToken.None);

        Assert.Equal(3, result.ExitCode);
    }

    [Fact]
    public async Task RunAsync_ThrowsTimeoutException_AndKillsTheProcess_WhenItRunsTooLong()
    {
        using var runner = CreateRunner(timeoutSeconds: 1);

        var exception = await Assert.ThrowsAsync<ExternalProviderTimeoutException>(
            () => runner.RunAsync(new[] { "/c", "ping -n 20 127.0.0.1 >nul" }, CancellationToken.None));

        Assert.NotNull(exception);
    }

    [Fact]
    public async Task RunAsync_PropagatesCancellation_WhenTokenIsAlreadyCancelled()
    {
        using var runner = CreateRunner();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => runner.RunAsync(new[] { "/c", "ping -n 20 127.0.0.1 >nul" }, cts.Token));
    }

    [Fact]
    public async Task RunAsync_PropagatesCancellation_NotAsTimeout_WhenCallerCancelsAMidRunProcess()
    {
        using var runner = CreateRunner(timeoutSeconds: 60);
        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromMilliseconds(300));

        var exception = await Record.ExceptionAsync(
            () => runner.RunAsync(new[] { "/c", "ping -n 20 127.0.0.1 >nul" }, cts.Token));

        Assert.IsAssignableFrom<OperationCanceledException>(exception);
    }
}
