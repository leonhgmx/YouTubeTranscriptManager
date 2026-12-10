namespace YouTubeTranscriptManager.Api.Configuration;

/// <summary>
/// Explicit CORS allowlist (section 8 of the spec: CORS must never be "*"). Bound
/// from the "Cors" configuration section.
/// </summary>
public sealed class CorsSettings
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } = [];
}
