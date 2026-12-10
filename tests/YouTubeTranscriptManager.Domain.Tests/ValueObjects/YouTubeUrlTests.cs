using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Domain.Tests.ValueObjects;

public class YouTubeUrlTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=pWi0b9w7-VY", "pWi0b9w7-VY")]
    [InlineData("https://youtube.com/watch?v=pWi0b9w7-VY", "pWi0b9w7-VY")]
    [InlineData("https://m.youtube.com/watch?v=pWi0b9w7-VY", "pWi0b9w7-VY")]
    [InlineData("https://www.youtube.com/watch?v=pWi0b9w7-VY&t=42s", "pWi0b9w7-VY")]
    [InlineData("https://www.youtube.com/watch?list=PL123&v=pWi0b9w7-VY", "pWi0b9w7-VY")]
    [InlineData("https://youtu.be/pWi0b9w7-VY", "pWi0b9w7-VY")]
    [InlineData("https://youtu.be/pWi0b9w7-VY?si=abc123", "pWi0b9w7-VY")]
    [InlineData("https://www.youtube.com/shorts/pWi0b9w7-VY", "pWi0b9w7-VY")]
    [InlineData("https://www.youtube.com/shorts/pWi0b9w7-VY?feature=share", "pWi0b9w7-VY")]
    public void Parse_AcceptsKnownYouTubeUrlVariants(string url, string expectedVideoId)
    {
        var result = YouTubeUrl.Parse(url);

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedVideoId, result.Value.VideoId.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a url")]
    [InlineData("ftp://www.youtube.com/watch?v=pWi0b9w7-VY")]
    [InlineData("https://www.notyoutube.com/watch?v=pWi0b9w7-VY")]
    [InlineData("https://evil.com/youtube.com/watch?v=pWi0b9w7-VY")]
    [InlineData("https://www.youtube.com.evil.com/watch?v=pWi0b9w7-VY")]
    [InlineData("https://www.youtube.com/playlist?list=PL123")]
    [InlineData("https://www.youtube.com/watch?v=short")]
    [InlineData("https://www.youtube.com/")]
    public void Parse_RejectsInvalidOrDisallowedUrls(string url)
    {
        var result = YouTubeUrl.Parse(url);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Parse_RejectsNullInput()
    {
        var result = YouTubeUrl.Parse(null);

        Assert.False(result.IsSuccess);
    }
}
