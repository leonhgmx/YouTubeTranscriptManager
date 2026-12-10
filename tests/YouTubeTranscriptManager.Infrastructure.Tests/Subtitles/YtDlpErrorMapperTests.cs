using YouTubeTranscriptManager.Application.Common;
using YouTubeTranscriptManager.Infrastructure.Processes;
using YouTubeTranscriptManager.Infrastructure.Subtitles;

namespace YouTubeTranscriptManager.Infrastructure.Tests.Subtitles;

public class YtDlpErrorMapperTests
{
    [Theory]
    [InlineData("ERROR: [youtube] abc123: Video unavailable")]
    [InlineData("ERROR: [youtube] zzzzzzzzzzz: This video is unavailable")]
    [InlineData("ERROR: Private video. Sign in if you've been granted access to this video")]
    [InlineData("This video has been removed by the uploader")]
    public void MapFailure_ReturnsVideoUnavailable_ForKnownUnavailabilityMessages(string stderr)
    {
        var result = new ProcessExecutionResult(1, string.Empty, stderr);

        var exception = YtDlpErrorMapper.MapFailure(result);

        Assert.IsType<VideoUnavailableException>(exception);
    }

    [Fact]
    public void MapFailure_ReturnsExternalProviderError_ForUnrecognizedFailures()
    {
        var result = new ProcessExecutionResult(2, string.Empty, "ERROR: unable to download webpage: timed out");

        var exception = YtDlpErrorMapper.MapFailure(result);

        Assert.IsType<ExternalProviderException>(exception);
    }
}
