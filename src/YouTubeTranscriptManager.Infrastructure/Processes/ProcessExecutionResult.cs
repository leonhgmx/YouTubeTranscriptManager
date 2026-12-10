namespace YouTubeTranscriptManager.Infrastructure.Processes;

/// <summary>The raw outcome of running an external process to completion.</summary>
public sealed record ProcessExecutionResult(int ExitCode, string StandardOutput, string StandardError);
