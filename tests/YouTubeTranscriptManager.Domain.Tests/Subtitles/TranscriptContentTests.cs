using YouTubeTranscriptManager.Domain.Subtitles;

namespace YouTubeTranscriptManager.Domain.Tests.Subtitles;

public class TranscriptContentTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t")]
    public void Create_RejectsEmptyOrWhitespaceText(string text)
    {
        var result = TranscriptContent.Create(text);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Create_RejectsNull()
    {
        var result = TranscriptContent.Create(null);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Create_ComputesWordCount_ConservingAccentsAndPunctuation()
    {
        var result = TranscriptContent.Create("Hola, ¿cómo estás? Esto es una prueba.");

        Assert.True(result.IsSuccess);
        Assert.Equal("Hola, ¿cómo estás? Esto es una prueba.", result.Value.Text);
        Assert.Equal(7, result.Value.WordCount);
    }

    [Fact]
    public void Create_DoesNotCollapseLegitimatelyRepeatedWords()
    {
        var result = TranscriptContent.Create("muy muy lejos");

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.WordCount);
        Assert.Equal("muy muy lejos", result.Value.Text);
    }

    [Fact]
    public void Create_TrimsSurroundingWhitespace()
    {
        var result = TranscriptContent.Create("  hola mundo  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("hola mundo", result.Value.Text);
        Assert.Equal(2, result.Value.WordCount);
    }
}
