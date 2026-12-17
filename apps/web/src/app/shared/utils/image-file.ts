export const ALLOWED_IMAGE_TYPES = [
  'image/jpeg',
  'image/png',
  'image/webp',
] as const;
export const MAX_IMAGE_BYTES = 2 * 1024 * 1024;

/**
 * Checks a file against the product image rules before anything is uploaded.
 * The Inventory service enforces the same rules again on its side.
 * @param file The picked file; only its type and size are read.
 * @returns A user-facing message, or null when the file is acceptable.
 */
export function validateImageFile(
  file: Pick<File, 'type' | 'size'>,
): string | null {
  if (!(ALLOWED_IMAGE_TYPES as readonly string[]).includes(file.type)) {
    return 'The image must be a JPEG, PNG or WebP file.';
  }
  if (file.size <= 0) {
    return 'The image file is empty.';
  }
  if (file.size > MAX_IMAGE_BYTES) {
    return 'The image must not be larger than 2 MB.';
  }
  return null;
}
