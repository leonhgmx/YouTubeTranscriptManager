using YouTubeTranscriptManager.Infrastructure.Configuration;

namespace YouTubeTranscriptManager.Infrastructure.Tests.Configuration;

public class YtDlpOptionsValidatorTests
{
    private readonly YtDlpOptionsValidator _validator = new();

    private static YtDlpOptions ValidOptions(string executablePath) => new()
    {
        ExecutablePath = executablePath,
        TimeoutSeconds = 60,
        MaxConcurrentProcesses = 2,
        DefaultLanguage = "es",
    };

    [Fact]
    public void Validate_Succeeds_WhenExecutableExistsAndValuesAreSane()
    {
        var existingFile = Path.GetTempFileName();
        try
        {
            var result = _validator.Validate(null, ValidOptions(existingFile));

            Assert.True(result.Succeeded);
        }
        finally
        {
            File.Delete(existingFile);
        }
    }

    [Fact]
    public void Validate_Fails_WhenExecutablePathDoesNotExist()
    {
        var options = ValidOptions(@"C:\does\not\exist\yt-dlp.exe");

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, f => f.Contains("ExecutablePath"));
    }

    [Fact]
    public void Validate_Fails_WhenExecutablePathIsEmpty()
    {
        var options = ValidOptions(string.Empty);

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_Fails_WhenTimeoutSecondsIsNotPositive(int timeout)
    {
        var existingFile = Path.GetTempFileName();
        try
        {
            var options = ValidOptions(existingFile);
            options.TimeoutSeconds = timeout;

            var result = _validator.Validate(null, options);

            Assert.True(result.Failed);
        }
        finally
        {
            File.Delete(existingFile);
        }
    }

    [Fact]
    public void Validate_Fails_WhenDefaultLanguageIsMalformed()
    {
        var existingFile = Path.GetTempFileName();
        try
        {
            var options = ValidOptions(existingFile);
            options.DefaultLanguage = "not-a-language-code";

            var result = _validator.Validate(null, options);

            Assert.True(result.Failed);
        }
        finally
        {
            File.Delete(existingFile);
        }
    }
}
