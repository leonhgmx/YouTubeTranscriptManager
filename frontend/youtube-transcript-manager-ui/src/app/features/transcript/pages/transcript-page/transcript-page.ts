import { Component, inject } from '@angular/core';
import { TranscriptForm, TranscriptFormValue } from '../../components/transcript-form/transcript-form';
import { TranscriptResult } from '../../components/transcript-result/transcript-result';
import { TranscriptStatus } from '../../components/transcript-status/transcript-status';
import { TranscriptStore } from '../../state/transcript-store';

/**
 * Container component for the whole feature: owns the (page-scoped)
 * TranscriptStore and wires the presentational components' outputs to it.
 * No HTTP, no business logic — just coordination (section 7 of the spec).
 */
@Component({
  selector: 'app-transcript-page',
  imports: [TranscriptForm, TranscriptStatus, TranscriptResult],
  providers: [TranscriptStore],
  templateUrl: './transcript-page.html',
  styleUrl: './transcript-page.scss',
})
export class TranscriptPage {
  protected readonly store = inject(TranscriptStore);

  onVideoUrlValidated(videoUrl: string | null): void {
    this.store.resetTranscript();

    if (videoUrl) {
      this.store.loadAvailableSubtitles(videoUrl);
    } else {
      this.store.resetSubtitles();
    }
  }

  onFormSubmitted(value: TranscriptFormValue): void {
    this.store.requestTranscript(value.videoUrl, value.language);
  }
}
