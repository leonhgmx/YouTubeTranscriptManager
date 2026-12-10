using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Domain.Tests.ValueObjects;

public class VideoIdTests
{
    [Theory]
    [InlineData("pWi0b9w7-VY")]
    [InlineData("___________")]
    [InlineData("-----------")]
    public void Create_AcceptsElevenCharacterIds(string raw)
    {
        var result = VideoId.Create(raw);

        Assert.True(result.IsSuccess);
        Assert.Equal(raw, result.Value.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("tooshort")]
    [InlineData("thisistoolongtobevalid")]
    [InlineData("has space!!")]
    [InlineData("has/slash12")]
    public void Create_RejectsInvalidIds(string raw)
    {
        var result = VideoId.Create(raw);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Create_RejectsNull()
    {
        var result = VideoId.Create(null);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void TwoVideoIdsWithSameValue_AreEqual()
    {
        var first = VideoId.Create("pWi0b9w7-VY").Value;
        var second = VideoId.Create("pWi0b9w7-VY").Value;

        Assert.Equal(first, second);
        Assert.True(first.Equals(second));
    }
}
