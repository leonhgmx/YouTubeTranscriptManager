import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../configuration/api-config';
import { AvailableSubtitlesResponse, TranscriptResponse } from '../models/transcript.models';

/**
 * The only place in this application that knows the Api's URLs and request
 * shapes. Components never call HttpClient directly (section 7 of the spec:
 * "No introducir lógica HTTP dentro de los componentes").
 */
@Injectable({ providedIn: 'root' })
export class TranscriptApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getAvailableSubtitles(videoUrl: string): Observable<AvailableSubtitlesResponse> {
    return this.http.get<AvailableSubtitlesResponse>(`${this.baseUrl}/transcripts/available-subtitles`, {
      params: { videoUrl },
    });
  }

  getTranscript(videoUrl: string, language: string): Observable<TranscriptResponse> {
    return this.http.post<TranscriptResponse>(`${this.baseUrl}/transcripts`, { videoUrl, language });
  }
}
