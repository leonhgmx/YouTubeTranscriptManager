import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { SubtitleTrackDto } from '../../../../core/models/transcript.models';
import { TranscriptForm } from './transcript-form';

describe('TranscriptForm', () => {
  let fixture: ComponentFixture<TranscriptForm>;
  let component: TranscriptForm;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [TranscriptForm] }).compileComponents();
    fixture = TestBed.createComponent(TranscriptForm);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('starts invalid with an empty url and language', () => {
    expect(component.form.invalid).toBe(true);
  });

  it('marks videoUrl as required when left empty and touched', () => {
    const control = component.form.controls.videoUrl;
    control.markAsTouched();
    fixture.detectChanges();

    expect(control.hasError('required')).toBe(true);
  });

  it('rejects a non-YouTube url', () => {
    const control = component.form.controls.videoUrl;
    control.setValue('https://vimeo.com/123456');

    expect(control.hasError('invalidYoutubeUrl')).toBe(true);
  });

  it('accepts a valid YouTube url', () => {
    const control = component.form.controls.videoUrl;
    control.setValue('https://www.youtube.com/watch?v=dQw4w9WgXcQ');

    expect(control.valid).toBe(true);
  });

  it('emits videoUrlValidated with the trimmed url, debounced, only for a valid url', fakeAsync(() => {
    const emitted: (string | null)[] = [];
    component.videoUrlValidated.subscribe((value) => emitted.push(value));

    component.form.controls.videoUrl.setValue('  https://www.youtube.com/watch?v=dQw4w9WgXcQ  ');
    tick(400);

    expect(emitted).toEqual(['https://www.youtube.com/watch?v=dQw4w9WgXcQ']);
  }));

  it('emits null for videoUrlValidated when the url becomes invalid', fakeAsync(() => {
    const emitted: (string | null)[] = [];
    component.videoUrlValidated.subscribe((value) => emitted.push(value));

    component.form.controls.videoUrl.setValue('https://vimeo.com/123456');
    tick(400);

    expect(emitted).toEqual([null]);
  }));

  it('defaults to Spanish, collapsed, whenever Spanish is available', () => {
    fixture.componentRef.setInput('availableTracks', [
      { language: 'en', type: 'Manual' },
      { language: 'es', type: 'Automatic' },
      { language: 'fr', type: 'Automatic' },
    ] satisfies SubtitleTrackDto[]);
    fixture.detectChanges();

    expect(component.form.controls.language.value).toBe('es');
    expect(component.showLanguageSelect()).toBe(false);
    expect(component.defaultLanguage()).toBe('es');
  });

  it('reveals the other languages, English first, once "ver opciones en otros idiomas" is toggled on', () => {
    fixture.componentRef.setInput('availableTracks', [
      { language: 'es', type: 'Automatic' },
      { language: 'fr', type: 'Automatic' },
      { language: 'en', type: 'Manual' },
    ]);
    fixture.detectChanges();

    component.onToggleOtherLanguages(true);
    fixture.detectChanges();

    expect(component.showLanguageSelect()).toBe(true);
    expect(component.otherLanguages()).toEqual(['en', 'fr']);
    expect(component.form.controls.language.value).toBe('en');
  });

  it('falls back to the other-languages selector, English preferred, when Spanish is not available', () => {
    fixture.componentRef.setInput('availableTracks', [
      { language: 'fr', type: 'Automatic' },
      { language: 'en', type: 'Manual' },
    ]);
    fixture.detectChanges();

    expect(component.defaultLanguage()).toBeNull();
    expect(component.showLanguageSelect()).toBe(true);
    expect(component.otherLanguages()).toEqual(['en', 'fr']);
    expect(component.form.controls.language.value).toBe('en');
  });

  it('clears the language when the available tracks become empty', () => {
    fixture.componentRef.setInput('availableTracks', [{ language: 'en', type: 'Manual' }]);
    fixture.detectChanges();
    component.form.controls.language.setValue('en');

    fixture.componentRef.setInput('availableTracks', []);
    fixture.detectChanges();

    expect(component.form.controls.language.value).toBe('');
  });

  it('keeps the user-selected language when it is still present in the new track list', () => {
    fixture.componentRef.setInput('availableTracks', [
      { language: 'en', type: 'Manual' },
      { language: 'fr', type: 'Automatic' },
    ]);
    fixture.detectChanges();
    component.form.controls.language.setValue('fr');

    fixture.componentRef.setInput('availableTracks', [
      { language: 'en', type: 'Manual' },
      { language: 'fr', type: 'Automatic' },
    ]);
    fixture.detectChanges();

    expect(component.form.controls.language.value).toBe('fr');
  });

  it('resets "ver opciones en otros idiomas" back off when a new track list arrives', () => {
    fixture.componentRef.setInput('availableTracks', [
      { language: 'es', type: 'Automatic' },
      { language: 'en', type: 'Manual' },
    ]);
    fixture.detectChanges();
    component.onToggleOtherLanguages(true);
    fixture.detectChanges();
    expect(component.form.controls.language.value).toBe('en');

    fixture.componentRef.setInput('availableTracks', [
      { language: 'es', type: 'Automatic' },
      { language: 'en', type: 'Manual' },
    ]);
    fixture.detectChanges();

    expect(component.showOtherLanguages()).toBe(false);
    expect(component.showLanguageSelect()).toBe(false);
    expect(component.form.controls.language.value).toBe('es');
  });

  it('does not emit formSubmitted and marks all as touched when the form is invalid', () => {
    const emitted: unknown[] = [];
    component.formSubmitted.subscribe((value) => emitted.push(value));

    component.onSubmit();

    expect(emitted).toEqual([]);
    expect(component.form.controls.videoUrl.touched).toBe(true);
  });

  it('emits formSubmitted with the trimmed form value when valid', () => {
    fixture.componentRef.setInput('availableTracks', [{ language: 'en', type: 'Manual' }]);
    fixture.detectChanges();

    component.form.controls.videoUrl.setValue('  https://www.youtube.com/watch?v=dQw4w9WgXcQ  ');
    component.form.controls.language.setValue('en');

    let emitted: unknown;
    component.formSubmitted.subscribe((value) => (emitted = value));
    component.onSubmit();

    expect(emitted).toEqual({ videoUrl: 'https://www.youtube.com/watch?v=dQw4w9WgXcQ', language: 'en' });
  });

  it('does not emit formSubmitted while isSubmitting is true, even if the form is valid', () => {
    fixture.componentRef.setInput('availableTracks', [{ language: 'en', type: 'Manual' }]);
    fixture.componentRef.setInput('isSubmitting', true);
    fixture.detectChanges();

    component.form.controls.videoUrl.setValue('https://www.youtube.com/watch?v=dQw4w9WgXcQ');
    component.form.controls.language.setValue('en');

    const emitted: unknown[] = [];
    component.formSubmitted.subscribe((value) => emitted.push(value));
    component.onSubmit();

    expect(emitted).toEqual([]);
  });
});
