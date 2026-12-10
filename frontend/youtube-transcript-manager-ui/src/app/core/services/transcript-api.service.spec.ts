import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../configuration/api-config';
import { AvailableSubtitlesResponse, TranscriptResponse } from '../models/transcript.models';
import { TranscriptApiService } from './transcript-api.service';

describe('TranscriptApiService', () => {
  const BASE_URL = 'http://test-api/api/v1';
  let service: TranscriptApiService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: BASE_URL },
      ],
    });

    service = TestBed.inject(TranscriptApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('requests available subtitles with the video url as a query param', () => {
    const expected: AvailableSubtitlesResponse = {
      videoId: 'dQw4w9WgXcQ',
      title: 'Some video',
      availableTracks: [{ language: 'en', type: 'Manual' }],
    };

    let actual: AvailableSubtitlesResponse | undefined;
    service.getAvailableSubtitles('https://youtu.be/dQw4w9WgXcQ').subscribe((response) => (actual = response));

    const req = httpMock.expectOne(
      (request) => request.url === `${BASE_URL}/transcripts/available-subtitles`,
    );
    expect(req.request.method).toBe('GET');
    expect(req.request.params.get('videoUrl')).toBe('https://youtu.be/dQw4w9WgXcQ');

    req.flush(expected);
    expect(actual).toEqual(expected);
  });

  it('posts the video url and language to request a transcript', () => {
    const expected: TranscriptResponse = {
      videoId: 'dQw4w9WgXcQ',
      title: 'Some video',
      language: 'es',
      subtitleType: 'Automatic',
      wordCount: 42,
      transcript: 'hola mundo',
    };

    let actual: TranscriptResponse | undefined;
    service.getTranscript('https://youtu.be/dQw4w9WgXcQ', 'es').subscribe((response) => (actual = response));

    const req = httpMock.expectOne(`${BASE_URL}/transcripts`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ videoUrl: 'https://youtu.be/dQw4w9WgXcQ', language: 'es' });

    req.flush(expected);
    expect(actual).toEqual(expected);
  });

  it('propagates a ProblemDetails error body for the caller to map', () => {
    let error: unknown;
    service.getTranscript('https://youtu.be/dQw4w9WgXcQ', 'es').subscribe({
      error: (err) => (error = err),
    });

    const req = httpMock.expectOne(`${BASE_URL}/transcripts`);
    req.flush(
      { title: 'Video no disponible', status: 404, failureReason: 'VideoUnavailable' },
      { status: 404, statusText: 'Not Found' },
    );

    expect((error as { status: number }).status).toBe(404);
    expect((error as { error: { failureReason: string } }).error.failureReason).toBe('VideoUnavailable');
  });
});
