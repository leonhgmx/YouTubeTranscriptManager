import { Component, input, signal } from '@angular/core';
import { TranscriptResponse } from '../../../../core/models/transcript.models';

type CopyState = 'idle' | 'copied' | 'error';

@Component({
  selector: 'app-transcript-result',
  templateUrl: './transcript-result.html',
  styleUrl: './transcript-result.scss',
})
export class TranscriptResult {
  readonly result = input.required<TranscriptResponse>();

  readonly copyState = signal<CopyState>('idle');

  async copyTranscript(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.result().transcript);
      this.copyState.set('copied');
    } catch {
      this.copyState.set('error');
    }

    setTimeout(() => this.copyState.set('idle'), 2500);
  }
}
