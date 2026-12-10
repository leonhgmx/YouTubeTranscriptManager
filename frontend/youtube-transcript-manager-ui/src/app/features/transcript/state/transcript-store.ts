import { inject, Injectable, signal } from '@angular/core';
import { toApiProblemDetails } from '../../../core/services/api-error.util';
import { TranscriptApiService } from '../../../core/services/transcript-api.service';
import {
  SubtitleTrackDto,
  TranscriptFailureReason,
  TranscriptResponse,
} from '../../../core/models/transcript.models';

export type AsyncStatus = 'idle' | 'loading' | 'success' | 'error';

export interface TranscriptErrorState {
  readonly reason: TranscriptFailureReason | null;
  readonly message: string;
}

const GENERIC_ERROR_MESSAGE = 'Ocurrió un error inesperado. Intenta nuevamente.';

/**
 * Holds every piece of state the transcript feature needs, as Signals, and is
 * the only thing in this feature that calls TranscriptApiService. Provided on
 * the page component (not root) so its state starts fresh on every visit to
 * the page, and so presentational components never need to know it exists —
 * they only receive inputs and emit outputs (section 7 of the spec:
 * "Mantener una separación clara entre presentación, estado y lógica").
 */
@Injectable()
export class TranscriptStore {
  private readonly api = inject(TranscriptApiService);

  readonly subtitlesStatus = signal<AsyncStatus>('idle');
  readonly availableTracks = signal<SubtitleTrackDto[]>([]);
  readonly subtitlesError = signal<TranscriptErrorState | null>(null);

  readonly transcriptStatus = signal<AsyncStatus>('idle');
  readonly transcriptResult = signal<TranscriptResponse | null>(null);
  readonly transcriptError = signal<TranscriptErrorState | null>(null);

  loadAvailableSubtitles(videoUrl: string): void {
    this.subtitlesStatus.set('loading');
    this.subtitlesError.set(null);
    this.availableTracks.set([]);

    this.api
      .getAvailableSubtitles(videoUrl)
      .subscribe({
        next: (response) => {
          this.availableTracks.set(response.availableTracks);
          this.subtitlesStatus.set('success');
        },
        error: (error: unknown) => {
          this.subtitlesError.set(this.toErrorState(error));
          this.subtitlesStatus.set('error');
        },
      });
  }

  requestTranscript(videoUrl: string, language: string): void {
    this.transcriptStatus.set('loading');
    this.transcriptError.set(null);
    this.transcriptResult.set(null);

    this.api
      .getTranscript(videoUrl, language)
      .subscribe({
        next: (response) => {
          this.transcriptResult.set(response);
          this.transcriptStatus.set('success');
        },
        error: (error: unknown) => {
          this.transcriptError.set(this.toErrorState(error));
          this.transcriptStatus.set('error');
        },
      });
  }

  resetSubtitles(): void {
    this.subtitlesStatus.set('idle');
    this.availableTracks.set([]);
    this.subtitlesError.set(null);
  }

  resetTranscript(): void {
    this.transcriptStatus.set('idle');
    this.transcriptResult.set(null);
    this.transcriptError.set(null);
  }

  private toErrorState(error: unknown): TranscriptErrorState {
    const problem = toApiProblemDetails(error);
    return {
      reason: problem?.failureReason ?? null,
      message: problem?.detail ?? GENERIC_ERROR_MESSAGE,
    };
  }
}
