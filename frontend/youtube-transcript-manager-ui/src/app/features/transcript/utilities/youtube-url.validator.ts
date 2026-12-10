import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

const ALLOWED_HOSTS = new Set(['youtube.com', 'www.youtube.com', 'm.youtube.com', 'youtu.be']);
const VIDEO_ID_PATTERN = /^[A-Za-z0-9_-]{11}$/;

/**
 * Client-side mirror of Domain's YouTubeUrl.Parse (same allowed hosts, same
 * URL shapes). This exists purely for immediate UX feedback — the Api
 * re-validates independently and is the actual source of truth (section 3.1
 * of the spec: never assume any URL containing "youtube" is valid, and never
 * trust a client-only check).
 */
export function youtubeUrlValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const raw = (control.value ?? '').toString().trim();
    if (!raw) {
      return null; // Validators.required reports emptiness; don't duplicate that error.
    }

    return extractVideoId(raw) ? null : { invalidYoutubeUrl: true };
  };
}

/** Returns the 11-character video id for a recognized YouTube URL, or null. */
export function extractVideoId(raw: string): string | null {
  let url: URL;
  try {
    url = new URL(raw);
  } catch {
    return null;
  }

  if (url.protocol !== 'http:' && url.protocol !== 'https:') {
    return null;
  }

  const host = url.hostname.toLowerCase();
  if (!ALLOWED_HOSTS.has(host)) {
    return null;
  }

  const segments = url.pathname.split('/').filter((segment) => segment.length > 0);

  if (host === 'youtu.be') {
    return segments[0] && VIDEO_ID_PATTERN.test(segments[0]) ? segments[0] : null;
  }

  if (segments[0] === 'watch') {
    const id = url.searchParams.get('v');
    return id && VIDEO_ID_PATTERN.test(id) ? id : null;
  }

  if (segments[0] === 'shorts' && segments[1]) {
    return VIDEO_ID_PATTERN.test(segments[1]) ? segments[1] : null;
  }

  return null;
}
