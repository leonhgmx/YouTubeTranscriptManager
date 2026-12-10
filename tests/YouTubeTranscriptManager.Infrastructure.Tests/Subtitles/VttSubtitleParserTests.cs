using YouTubeTranscriptManager.Infrastructure.Subtitles;

namespace YouTubeTranscriptManager.Infrastructure.Tests.Subtitles;

public class VttSubtitleParserTests
{
    private readonly VttSubtitleParser _parser = new();

    [Fact]
    public void Parse_ReadsTimedCues_FromSimpleManualVtt()
    {
        var cues = _parser.Parse(VttFixture.Load("manual-simple.vtt"));

        Assert.Equal(2, cues.Count);
        Assert.Equal("Hola a todos.", cues[0].Text);
        Assert.Equal(TimeSpan.Zero, cues[0].Start);
        Assert.Equal(TimeSpan.FromSeconds(2), cues[0].End);
        Assert.Equal("Bienvenidos al video.", cues[1].Text);
        Assert.Equal(TimeSpan.FromMilliseconds(2500), cues[1].Start);
    }

    [Fact]
    public void Parse_StripsInlineTagsAndDecodesEntities()
    {
        var cues = _parser.Parse(VttFixture.Load("with-formatting-tags.vtt"));

        Assert.Equal(2, cues.Count);
        Assert.Equal("Hola a todos", cues[0].Text);
        Assert.Equal("Bienvenidos & gracias por ver.", cues[1].Text);
    }

    [Fact]
    public void Parse_ReturnsEmptyList_ForVttWithNoCues()
    {
        var cues = _parser.Parse(VttFixture.Load("empty.vtt"));

        Assert.Empty(cues);
    }

    [Fact]
    public void Parse_PreservesAccentsAndPunctuation()
    {
        var cues = _parser.Parse(VttFixture.Load("unicode.vtt"));

        Assert.Equal("¿Cómo estás? Muy bien, gracias.", cues[0].Text);
        Assert.Equal("Ñandú, güiro y jalapeño.", cues[1].Text);
    }

    [Fact]
    public void Parse_HandlesCuesWithNumericIdentifiers_AndCuesWithout()
    {
        // manual-simple.vtt uses numeric identifiers; automatic-with-duplication.vtt does not.
        var cues = _parser.Parse(VttFixture.Load("automatic-with-duplication.vtt"));

        Assert.Equal(3, cues.Count);
        Assert.Equal("hola", cues[0].Text);
    }
}
