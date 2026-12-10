namespace YouTubeTranscriptManager.Infrastructure.Configuration;

/// <summary>
/// Options Pattern configuration for the yt-dlp integration. Bound from the
/// "YtDlp" section of appsettings.json — never hardcoded, since the executable's
/// location is machine-specific (see docs/setup-windows.md).
/// </summary>
public sealed class YtDlpOptions
{
    public const string SectionName = "YtDlp";

    /// <summary>Absolute path to yt-dlp.exe. Required; validated to exist at startup.</summary>
    public string ExecutablePath { get; set; } = string.Empty;

    /// <summary>Directory used to write subtitle files yt-dlp produces, cleaned up after each request.</summary>
    public string TemporaryDirectory { get; set; } = Path.Combine(Path.GetTempPath(), "YouTubeTranscriptManager");

    /// <summary>Maximum time a single yt-dlp invocation may run before being killed.</summary>
    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>Upper bound on concurrently running yt-dlp processes.</summary>
    public int MaxConcurrentProcesses { get; set; } = 2;

    /// <summary>Language requested when the caller does not specify one.</summary>
    public string DefaultLanguage { get; set; } = "en";
}
