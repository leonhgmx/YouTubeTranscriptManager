export type SubtitleType = 'Manual' | 'Automatic';

export interface SubtitleTrackDto {
  language: string;
  type: SubtitleType;
}

export interface TranscriptResponse {
  videoId: string;
  title: string | null;
  language: string;
  subtitleType: SubtitleType;
  wordCount: number;
  transcript: string;
}

export interface AvailableSubtitlesResponse {
  videoId: string;
  title: string | null;
  availableTracks: SubtitleTrackDto[];
}

/** Mirrors YouTubeTranscriptManager.Application.Common.TranscriptFailureReason. */
export type TranscriptFailureReason =
  | 'InvalidUrl'
  | 'VideoUnavailable'
  | 'SubtitlesNotFound'
  | 'LanguageNotAvailable'
  | 'ProviderError'
  | 'Timeout'
  | 'UnexpectedError';

/** RFC 9110 ProblemDetails shape, plus the `failureReason` extension the Api adds. */
export interface ApiProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  failureReason?: TranscriptFailureReason;
}
