import { FormControl } from '@angular/forms';
import { extractVideoId, youtubeUrlValidator } from './youtube-url.validator';

describe('extractVideoId', () => {
  const VALID_ID = 'dQw4w9WgXcQ';

  const validUrls = [
    `https://www.youtube.com/watch?v=${VALID_ID}`,
    `https://youtube.com/watch?v=${VALID_ID}`,
    `https://m.youtube.com/watch?v=${VALID_ID}`,
    `https://www.youtube.com/watch?v=${VALID_ID}&t=10s`,
    `https://youtu.be/${VALID_ID}`,
    `https://www.youtube.com/shorts/${VALID_ID}`,
  ];

  for (const url of validUrls) {
    it(`extracts the video id from ${url}`, () => {
      expect(extractVideoId(url)).toBe(VALID_ID);
    });
  }

  const invalidUrls = [
    '',
    'not-a-url',
    'ftp://www.youtube.com/watch?v=dQw4w9WgXcQ',
    'https://vimeo.com/123456',
    'https://evil.com/?youtube.com=https://www.youtube.com/watch?v=dQw4w9WgXcQ',
    'https://www.youtube.com/watch?v=short',
    'https://www.youtube.com/',
    'https://youtu.be/',
  ];

  for (const url of invalidUrls) {
    it(`rejects ${url || '(empty string)'}`, () => {
      expect(extractVideoId(url)).toBeNull();
    });
  }
});

describe('youtubeUrlValidator', () => {
  const validator = youtubeUrlValidator();

  it('reports no error for an empty value (left to Validators.required)', () => {
    expect(validator(new FormControl(''))).toBeNull();
  });

  it('accepts a recognized YouTube URL', () => {
    expect(validator(new FormControl('https://www.youtube.com/watch?v=dQw4w9WgXcQ'))).toBeNull();
  });

  it('flags an unrecognized URL as invalidYoutubeUrl', () => {
    expect(validator(new FormControl('https://vimeo.com/123456'))).toEqual({ invalidYoutubeUrl: true });
  });

  it('trims surrounding whitespace before validating', () => {
    expect(validator(new FormControl('  https://youtu.be/dQw4w9WgXcQ  '))).toBeNull();
  });
});
