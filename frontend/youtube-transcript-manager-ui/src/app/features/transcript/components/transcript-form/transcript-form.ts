import { Component, computed, effect, input, output, signal } from '@angular/core';
import { outputFromObservable } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { debounceTime, distinctUntilChanged, map } from 'rxjs';
import { SubtitleTrackDto } from '../../../../core/models/transcript.models';
import { AsyncStatus, TranscriptErrorState } from '../../state/transcript-store';
import { LoadingIndicator } from '../../../../shared/components/loading-indicator/loading-indicator';
import { youtubeUrlValidator } from '../../utilities/youtube-url.validator';

export interface TranscriptFormValue {
  videoUrl: string;
  language: string;
}

/** Español es el idioma que se pide por defecto siempre que esté disponible. */
const DEFAULT_LANGUAGE = 'es';

/** Dentro de "otros idiomas", inglés se ofrece primero cuando está disponible. */
const PREFERRED_OTHER_LANGUAGE = 'en';

/**
 * Purely presentational: owns the Reactive Form and its client-side
 * validation, but never calls HttpClient and never reads the store directly
 * — it only receives data as inputs and reports intent as outputs, so the
 * page component stays the single place that wires form events to state
 * (section 7 of the spec).
 */
@Component({
  selector: 'app-transcript-form',
  imports: [ReactiveFormsModule, LoadingIndicator],
  templateUrl: './transcript-form.html',
  styleUrl: './transcript-form.scss',
})
export class TranscriptForm {
  readonly availableTracks = input<SubtitleTrackDto[]>([]);
  readonly subtitlesStatus = input<AsyncStatus>('idle');
  readonly subtitlesError = input<TranscriptErrorState | null>(null);
  readonly isSubmitting = input(false);

  readonly formSubmitted = output<TranscriptFormValue>();

  private readonly formBuilder = new FormBuilder();

  readonly form = this.formBuilder.nonNullable.group({
    videoUrl: ['', [Validators.required, youtubeUrlValidator()]],
    language: ['', [Validators.required]],
  });

  readonly videoUrlValidated = outputFromObservable(
    this.form.controls.videoUrl.valueChanges.pipe(
      debounceTime(400),
      map((value) => value.trim()),
      distinctUntilChanged(),
      map((trimmed) => (trimmed.length > 0 && this.form.controls.videoUrl.valid ? trimmed : null)),
    ),
  );

  /** Whether the user has opted into picking a language other than the Spanish default. */
  readonly showOtherLanguages = signal(false);

  /** Distinct language codes available, manual/automatic duplicates collapsed, in the order the Api reported them. */
  private readonly availableLanguages = computed(() => {
    const seen = new Set<string>();
    const languages: string[] = [];
    for (const track of this.availableTracks()) {
      if (!seen.has(track.language)) {
        seen.add(track.language);
        languages.push(track.language);
      }
    }
    return languages;
  });

  /** Spanish whenever it's among the available languages; otherwise there is no default to collapse the others behind. */
  readonly defaultLanguage = computed(() =>
    this.availableLanguages().includes(DEFAULT_LANGUAGE) ? DEFAULT_LANGUAGE : null,
  );

  /** Every language other than the default, with English moved to the front when present. */
  readonly otherLanguages = computed(() => {
    const languages = this.availableLanguages().filter((language) => language !== this.defaultLanguage());
    const preferredIndex = languages.indexOf(PREFERRED_OTHER_LANGUAGE);
    if (preferredIndex > 0) {
      const [preferred] = languages.splice(preferredIndex, 1);
      languages.unshift(preferred);
    }
    return languages;
  });

  /** False only while Spanish is the (collapsed) default: that's the one case with no select to show. */
  readonly showLanguageSelect = computed(() => this.defaultLanguage() === null || this.showOtherLanguages());

  constructor() {
    // Reset to "show the Spanish default, collapsed" every time a new track list comes in.
    effect(() => {
      this.availableTracks();
      this.showOtherLanguages.set(false);
    });

    // Keep the language control in sync with whichever option set is currently offered.
    effect(() => {
      const defaultLanguage = this.defaultLanguage();
      const languageControl = this.form.controls.language;

      if (defaultLanguage !== null && !this.showOtherLanguages()) {
        languageControl.setValue(defaultLanguage);
        return;
      }

      const options = this.otherLanguages();
      if (options.length === 0) {
        languageControl.setValue('');
        return;
      }

      if (!options.includes(languageControl.value)) {
        languageControl.setValue(options[0]);
      }
    });
  }

  onToggleOtherLanguages(checked: boolean): void {
    this.showOtherLanguages.set(checked);
  }

  onSubmit(): void {
    if (this.form.invalid || this.isSubmitting()) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.formSubmitted.emit({ videoUrl: value.videoUrl.trim(), language: value.language });
  }
}
