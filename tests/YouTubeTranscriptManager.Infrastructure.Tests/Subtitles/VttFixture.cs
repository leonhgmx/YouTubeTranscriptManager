using YouTubeTranscriptManager.Application.Models;

namespace YouTubeTranscriptManager.Infrastructure.Tests.Subtitles;

internal static class VttFixture
{
    public static RawSubtitleContent Load(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName);
        return new RawSubtitleContent(File.ReadAllText(path), "vtt");
    }
}
