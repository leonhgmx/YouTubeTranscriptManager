import { Component, computed, input } from '@angular/core';
import { TranscriptFailureReason } from '../../../../core/models/transcript.models';
import { LoadingIndicator } from '../../../../shared/components/loading-indicator/loading-indicator';
import { AsyncStatus, TranscriptErrorState } from '../../state/transcript-store';

const ERROR_TITLES: Record<TranscriptFailureReason, string> = {
  InvalidUrl: 'URL inválida',
  VideoUnavailable: 'Video no disponible',
  SubtitlesNotFound: 'Sin subtítulos disponibles',
  LanguageNotAvailable: 'Idioma no disponible',
  ProviderError: 'Error del proveedor de subtítulos',
  Timeout: 'Tiempo de espera agotado',
  UnexpectedError: 'Error inesperado',
};

/** Shows the loading/error state of the main transcript request (not the subtitle listing, which the form owns). */
@Component({
  selector: 'app-transcript-status',
  imports: [LoadingIndicator],
  templateUrl: './transcript-status.html',
  styleUrl: './transcript-status.scss',
})
export class TranscriptStatus {
  readonly status = input.required<AsyncStatus>();
  readonly error = input<TranscriptErrorState | null>(null);

  readonly errorTitle = computed(() => {
    const reason = this.error()?.reason;
    return reason ? ERROR_TITLES[reason] : 'Error';
  });
}
