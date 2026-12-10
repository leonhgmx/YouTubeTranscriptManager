import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Subject } from 'rxjs';
import { TranscriptApiService } from '../../../core/services/transcript-api.service';
import { AvailableSubtitlesResponse, TranscriptResponse } from '../../../core/models/transcript.models';
import { TranscriptStore } from './transcript-store';

describe('TranscriptStore', () => {
  let store: TranscriptStore;
  let api: jasmine.SpyObj<TranscriptApiService>;

  beforeEach(() => {
    api = jasmine.createSpyObj<TranscriptApiService>('TranscriptApiService', [
      'getAvailableSubtitles',
      'getTranscript',
    ]);

    TestBed.configureTestingModule({
      providers: [TranscriptStore, { provide: TranscriptApiService, useValue: api }],
    });

    store = TestBed.inject(TranscriptStore);
  });

  it('starts idle with no data', () => {
    expect(store.subtitlesStatus()).toBe('idle');
    expect(store.transcriptStatus()).toBe('idle');
    expect(store.availableTracks()).toEqual([]);
    expect(store.transcriptResult()).toBeNull();
  });

  it('loads available subtitles and reports success', () => {
    const response: AvailableSubtitlesResponse = {
      videoId: 'dQw4w9WgXcQ',
      title: 'Some video',
      availableTracks: [{ language: 'en', type: 'Manual' }],
    };
    const subject = new Subject<AvailableSubtitlesResponse>();
    api.getAvailableSubtitles.and.returnValue(subject.asObservable());

    store.loadAvailableSubtitles('https://youtu.be/dQw4w9WgXcQ');
    expect(store.subtitlesStatus()).toBe('loading');

    subject.next(response);
    expect(store.subtitlesStatus()).toBe('success');
    expect(store.availableTracks()).toEqual(response.availableTracks);
  });

  it('maps a failed subtitles request to an error state with the failure reason', () => {
    const subject = new Subject<AvailableSubtitlesResponse>();
    api.getAvailableSubtitles.and.returnValue(subject.asObservable());

    store.loadAvailableSubtitles('https://youtu.be/dQw4w9WgXcQ');
    subject.error(
      new HttpErrorResponse({ status: 404, error: { detail: 'No existe.', failureReason: 'VideoUnavailable' } }),
    );

    expect(store.subtitlesStatus()).toBe('error');
    expect(store.subtitlesError()).toEqual({ reason: 'VideoUnavailable', message: 'No existe.' });
  });

  it('falls back to a generic message when the error has no ProblemDetails body', () => {
    const subject = new Subject<AvailableSubtitlesResponse>();
    api.getAvailableSubtitles.and.returnValue(subject.asObservable());

    store.loadAvailableSubtitles('https://youtu.be/dQw4w9WgXcQ');
    subject.error(new HttpErrorResponse({ status: 0 }));

    expect(store.subtitlesError()?.reason).toBeNull();
    expect(store.subtitlesError()?.message).toBe('Ocurrió un error inesperado. Intenta nuevamente.');
  });

  it('requests a transcript and reports success', () => {
    const response: TranscriptResponse = {
      videoId: 'dQw4w9WgXcQ',
      title: 'Some video',
      language: 'es',
      subtitleType: 'Manual',
      wordCount: 2,
      transcript: 'hola mundo',
    };
    const subject = new Subject<TranscriptResponse>();
    api.getTranscript.and.returnValue(subject.asObservable());

    store.requestTranscript('https://youtu.be/dQw4w9WgXcQ', 'es');
    expect(store.transcriptStatus()).toBe('loading');

    subject.next(response);
    expect(store.transcriptStatus()).toBe('success');
    expect(store.transcriptResult()).toEqual(response);
  });

  it('resets subtitles state back to idle', () => {
    const subject = new Subject<AvailableSubtitlesResponse>();
    api.getAvailableSubtitles.and.returnValue(subject.asObservable());
    store.loadAvailableSubtitles('https://youtu.be/dQw4w9WgXcQ');
    subject.next({ videoId: 'x', title: null, availableTracks: [{ language: 'en', type: 'Manual' }] });

    store.resetSubtitles();

    expect(store.subtitlesStatus()).toBe('idle');
    expect(store.availableTracks()).toEqual([]);
    expect(store.subtitlesError()).toBeNull();
  });

  it('resets transcript state back to idle', () => {
    const subject = new Subject<TranscriptResponse>();
    api.getTranscript.and.returnValue(subject.asObservable());
    store.requestTranscript('https://youtu.be/dQw4w9WgXcQ', 'es');
    subject.error(new HttpErrorResponse({ status: 500 }));

    store.resetTranscript();

    expect(store.transcriptStatus()).toBe('idle');
    expect(store.transcriptResult()).toBeNull();
    expect(store.transcriptError()).toBeNull();
  });
});
