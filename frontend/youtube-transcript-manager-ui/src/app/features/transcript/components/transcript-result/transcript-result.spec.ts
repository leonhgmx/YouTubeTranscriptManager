import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { TranscriptResponse } from '../../../../core/models/transcript.models';
import { TranscriptResult } from './transcript-result';

const RESULT: TranscriptResponse = {
  videoId: 'dQw4w9WgXcQ',
  title: 'Some video',
  language: 'es',
  subtitleType: 'Manual',
  wordCount: 2,
  transcript: 'hola mundo',
};

describe('TranscriptResult', () => {
  let fixture: ComponentFixture<TranscriptResult>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [TranscriptResult] }).compileComponents();
    fixture = TestBed.createComponent(TranscriptResult);
    fixture.componentRef.setInput('result', RESULT);
    fixture.detectChanges();
  });

  it('renders the transcript metadata and text', () => {
    const text: string = fixture.nativeElement.textContent;
    expect(text).toContain('Some video');
    expect(text).toContain(RESULT.videoId);
    expect(text).toContain('Manual');
    expect(text).toContain('hola mundo');
  });

  it('falls back to a generic title when the video has none', () => {
    fixture.componentRef.setInput('result', { ...RESULT, title: null });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Transcripción');
  });

  it('copies the transcript to the clipboard and shows success feedback', fakeAsync(() => {
    const writeText = jasmine.createSpy('writeText').and.resolveTo();
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });

    fixture.componentInstance.copyTranscript();
    tick();
    fixture.detectChanges();

    expect(writeText).toHaveBeenCalledWith('hola mundo');
    expect(fixture.componentInstance.copyState()).toBe('copied');
    expect(fixture.nativeElement.textContent).toContain('¡Copiado!');

    tick(2500);
    expect(fixture.componentInstance.copyState()).toBe('idle');
  }));

  it('shows error feedback when the clipboard write fails', fakeAsync(() => {
    const writeText = jasmine.createSpy('writeText').and.rejectWith(new Error('denied'));
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });

    fixture.componentInstance.copyTranscript();
    tick();
    fixture.detectChanges();

    expect(fixture.componentInstance.copyState()).toBe('error');
    expect(fixture.nativeElement.textContent).toContain('No se pudo copiar');

    tick(2500);
  }));
});
