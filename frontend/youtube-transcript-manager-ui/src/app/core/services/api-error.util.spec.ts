import { HttpErrorResponse } from '@angular/common/http';
import { toApiProblemDetails } from './api-error.util';

describe('toApiProblemDetails', () => {
  it('extracts the ProblemDetails body from an HttpErrorResponse', () => {
    const error = new HttpErrorResponse({
      status: 404,
      error: { title: 'Video no disponible', status: 404, failureReason: 'VideoUnavailable' },
    });

    expect(toApiProblemDetails(error)).toEqual({
      title: 'Video no disponible',
      status: 404,
      failureReason: 'VideoUnavailable',
    });
  });

  it('returns null when the error has no body at all', () => {
    const error = new HttpErrorResponse({ status: 0 });
    expect(toApiProblemDetails(error)).toBeNull();
  });

  it('returns null for a plain, non-HttpErrorResponse error', () => {
    expect(toApiProblemDetails(new Error('boom'))).toBeNull();
  });
});
