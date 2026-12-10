using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Infrastructure.Subtitles;

/// <summary>
/// Builds the canonical watch URL passed to yt-dlp. Safe by construction: the only
/// input is an already-validated <see cref="VideoId"/> (11 characters,
/// <c>[A-Za-z0-9_-]</c> only — see Domain), never raw user input, and it becomes a
/// single <see cref="System.Diagnostics.ProcessStartInfo.ArgumentList"/> entry rather
/// than text interpolated into a shell command.
/// </summary>
internal static class YouTubeWatchUrl
{
    public static string For(VideoId videoId) => $"https://www.youtube.com/watch?v={videoId.Value}";
}
