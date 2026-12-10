import { InjectionToken } from '@angular/core';
import { environment } from '../../../environments/environment';

/** Injectable so tests can override it instead of importing the real environment. */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  factory: () => environment.apiBaseUrl,
});
