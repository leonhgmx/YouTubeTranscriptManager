using Microsoft.Extensions.Logging;
using YouTubeTranscriptManager.Application.Abstractions;
using YouTubeTranscriptManager.Application.Common;
using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Domain.Subtitles;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Application.UseCases;

/// <summary>
/// Orchestrates the full "URL in, transcript out" flow: validate the request, resolve
/// video metadata, pick a subtitle track per the Domain's selection policy, fetch and
/// normalize its content. Every step that can fail for a business reason (not just a
/// bug) returns a <see cref="UseCaseResult{T}"/> instead of throwing.
/// </summary>
public sealed class GetTranscriptUseCase
{
    private readonly IVideoMetadataProvider _metadataProvider;
    private readonly ISubtitleProvider _subtitleProvider;
    private readonly ISubtitleParser _subtitleParser;
    private readonly ITranscriptNormalizer _normalizer;
    private readonly ILogger<GetTranscriptUseCase> _logger;

    public GetTranscriptUseCase(
        IVideoMetadataProvider metadataProvider,
        ISubtitleProvider subtitleProvider,
        ISubtitleParser subtitleParser,
        ITranscriptNormalizer normalizer,
        ILogger<GetTranscriptUseCase> logger)
    {
        _metadataProvider = metadataProvider;
        _subtitleProvider = subtitleProvider;
        _subtitleParser = subtitleParser;
        _normalizer = normalizer;
        _logger = logger;
    }

    public async Task<UseCaseResult<TranscriptResult>> ExecuteAsync(
        string? rawUrl, string? rawLanguage, CancellationToken cancellationToken)
    {
        var urlResult = YouTubeUrl.Parse(rawUrl);
        if (!urlResult.IsSuccess)
        {
            return UseCaseResult<TranscriptResult>.Failure(TranscriptFailureReason.InvalidUrl, urlResult.Error!);
        }

        var languageResult = LanguageCode.Create(rawLanguage);
        if (!languageResult.IsSuccess)
        {
            return UseCaseResult<TranscriptResult>.Failure(TranscriptFailureReason.InvalidUrl, languageResult.Error!);
        }

        var videoId = urlResult.Value.VideoId;
        var language = languageResult.Value;

        try
        {
            var metadata = await _metadataProvider.GetMetadataAsync(videoId, cancellationToken);
            var availableTracks = await _subtitleProvider.GetAvailableTracksAsync(videoId, cancellationToken);

            var selection = SubtitleTrackSelectionPolicy.Select(availableTracks, language);
            if (!selection.IsSuccess)
            {
                var reason = selection.FailureReason == SubtitleSelectionFailure.NoTracksAvailable
                    ? TranscriptFailureReason.SubtitlesNotFound
                    : TranscriptFailureReason.LanguageNotAvailable;
                return UseCaseResult<TranscriptResult>.Failure(
                    reason, "No se encontraron subtítulos utilizables para el video e idioma solicitados.");
            }

            var selectedTrack = selection.SelectedTrack!;
            var rawContent = await _subtitleProvider.GetTrackContentAsync(videoId, selectedTrack, cancellationToken);
            var cues = _subtitleParser.Parse(rawContent);
            var normalized = _normalizer.Normalize(cues);
            if (!normalized.IsSuccess)
            {
                return UseCaseResult<TranscriptResult>.Failure(TranscriptFailureReason.SubtitlesNotFound, normalized.Error!);
            }

            var result = new TranscriptResult(videoId, metadata.Title, language, selectedTrack.Kind, normalized.Value);
            return UseCaseResult<TranscriptResult>.Success(result);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (VideoUnavailableException)
        {
            return UseCaseResult<TranscriptResult>.Failure(TranscriptFailureReason.VideoUnavailable, "El video no está disponible.");
        }
        catch (ExternalProviderTimeoutException ex)
        {
            _logger.LogWarning(ex, "Timeout del proveedor externo al procesar el video {VideoId}", videoId);
            return UseCaseResult<TranscriptResult>.Failure(TranscriptFailureReason.Timeout, "La operación superó el tiempo máximo permitido.");
        }
        catch (ExternalProviderException ex)
        {
            _logger.LogError(ex, "Error del proveedor externo al procesar el video {VideoId}", videoId);
            return UseCaseResult<TranscriptResult>.Failure(TranscriptFailureReason.ProviderError, "Ocurrió un error al obtener los subtítulos.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al procesar el video {VideoId}", videoId);
            return UseCaseResult<TranscriptResult>.Failure(TranscriptFailureReason.UnexpectedError, "Ocurrió un error inesperado.");
        }
    }
}
