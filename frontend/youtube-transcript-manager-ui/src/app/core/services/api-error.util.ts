import { HttpErrorResponse } from '@angular/common/http';
import { ApiProblemDetails } from '../models/transcript.models';

/**
 * Angular's HttpClient already parses a JSON error body into `error.error`.
 * This narrows that `unknown` down to the ProblemDetails shape the Api always
 * returns for a business-rule failure, or null for anything else (a network
 * failure, a malformed response, a bug) so the caller can fall back to a
 * generic message instead of displaying raw error internals.
 */
export function toApiProblemDetails(error: unknown): ApiProblemDetails | null {
  if (error instanceof HttpErrorResponse && error.error && typeof error.error === 'object') {
    return error.error as ApiProblemDetails;
  }
  return null;
}
