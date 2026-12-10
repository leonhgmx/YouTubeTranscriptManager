using YouTubeTranscriptManager.Application.Common;
using YouTubeTranscriptManager.Infrastructure.Processes;

namespace YouTubeTranscriptManager.Infrastructure.Subtitles;

/// <summary>
/// Classifies a failed yt-dlp run. yt-dlp has no stable machine-readable error code
/// for "video unavailable" vs. "something else went wrong" — only human-readable
/// stderr text — so this is a best-effort substring match on the known phrasings it
/// prints for an inaccessible video. Anything that doesn't match is treated as a
/// generic provider error rather than guessed at further.
/// </summary>
public static class YtDlpErrorMapper
{
    private static readonly string[] UnavailabilityMarkers =
    {
        "video unavailable",
        "video is unavailable",
        "private video",
        "this video has been removed",
        "members-only content",
        "account associated with this video",
        "video is no longer available",
        "video has been removed",
    };

    public static Exception MapFailure(ProcessExecutionResult result)
    {
        var stderr = result.StandardError ?? string.Empty;

        if (Array.Exists(UnavailabilityMarkers, marker => stderr.Contains(marker, StringComparison.OrdinalIgnoreCase)))
        {
            return new VideoUnavailableException(
                $"El video no está disponible (yt-dlp exit code {result.ExitCode}).");
        }

        return new ExternalProviderException(
            $"yt-dlp finalizó con código {result.ExitCode}. stderr: {stderr}");
    }
}
