namespace YouTubeTranscriptManager.Application.Common;

/// <summary>
/// Thrown by an <c>IVideoMetadataProvider</c> implementation when the requested video
/// does not exist, is private, or was removed. Distinct from
/// <see cref="ExternalProviderException"/> because it is a fact about the video, not a
/// failure of the provider itself.
/// </summary>
public sealed class VideoUnavailableException : Exception
{
    public VideoUnavailableException(string message) : base(message)
    {
    }
}

/// <summary>
/// Thrown by an infrastructure adapter (metadata/subtitle provider) when it could not
/// complete the operation for reasons unrelated to the video's own availability —
/// process failures, malformed provider output, network errors, etc. Use cases catch
/// this and translate it into <see cref="TranscriptFailureReason.ProviderError"/>
/// without leaking the inner exception's details to callers.
/// </summary>
public class ExternalProviderException : Exception
{
    public ExternalProviderException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// A specialization of <see cref="ExternalProviderException"/> raised when the
/// provider did not finish within its configured time budget.
/// </summary>
public sealed class ExternalProviderTimeoutException : ExternalProviderException
{
    public ExternalProviderTimeoutException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
