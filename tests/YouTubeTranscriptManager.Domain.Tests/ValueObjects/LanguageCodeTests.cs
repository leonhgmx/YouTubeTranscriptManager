using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Domain.Tests.ValueObjects;

public class LanguageCodeTests
{
    [Theory]
    [InlineData("es", "es")]
    [InlineData("ES", "es")]
    [InlineData("en", "en")]
    [InlineData("es-ES", "es-ES")]
    [InlineData("es-es", "es-ES")]
    [InlineData("EN-us", "en-US")]
    public void Create_NormalizesCasing(string raw, string expected)
    {
        var result = LanguageCode.Create(raw);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("e")]
    [InlineData("12")]
    [InlineData("es-")]
    [InlineData("es-ESP")]
    public void Create_RejectsInvalidTags(string raw)
    {
        var result = LanguageCode.Create(raw);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void TwoEquivalentTags_AreEqualAfterNormalization()
    {
        var first = LanguageCode.Create("ES").Value;
        var second = LanguageCode.Create("es").Value;

        Assert.Equal(first, second);
    }
}
