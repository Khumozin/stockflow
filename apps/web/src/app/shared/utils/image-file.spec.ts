import { describe, expect, it } from 'vitest';
import { MAX_IMAGE_BYTES, validateImageFile } from './image-file';

describe('validateImageFile()', () => {
  it.each(['image/jpeg', 'image/png', 'image/webp'])(
    'should accept %s',
    type => {
      expect(validateImageFile({ type, size: 1000 })).toBeNull();
    },
  );

  it.each(['image/gif', 'image/svg+xml', 'application/pdf', 'text/html', ''])(
    'should reject the unsupported type "%s"',
    type => {
      expect(validateImageFile({ type, size: 1000 })).toBe(
        'The image must be a JPEG, PNG or WebP file.',
      );
    },
  );

  it('should accept a file of exactly 2 MB', () => {
    expect(
      validateImageFile({ type: 'image/png', size: MAX_IMAGE_BYTES }),
    ).toBeNull();
  });

  it('should reject a file over 2 MB', () => {
    expect(
      validateImageFile({ type: 'image/png', size: MAX_IMAGE_BYTES + 1 }),
    ).toBe('The image must not be larger than 2 MB.');
  });

  it('should reject an empty file', () => {
    expect(validateImageFile({ type: 'image/png', size: 0 })).toBe(
      'The image file is empty.',
    );
  });
});
