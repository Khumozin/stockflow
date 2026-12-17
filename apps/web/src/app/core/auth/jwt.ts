/**
 * Decodes the payload of a JWT without verifying it. Verification is the BFF's job;
 * the frontend only reads claims to render the UI.
 * @param token The compact JWT string.
 * @returns The claims object.
 * @throws Error when the token is malformed.
 */
export function decodeJwt(token: string): Record<string, unknown> {
  const parts = token.split('.');
  if (parts.length !== 3) {
    throw new Error('Malformed JWT.');
  }
  const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
  const padded = base64.padEnd(
    base64.length + ((4 - (base64.length % 4)) % 4),
    '=',
  );
  const json = new TextDecoder().decode(
    Uint8Array.from(atob(padded), c => c.charCodeAt(0)),
  );
  return JSON.parse(json) as Record<string, unknown>;
}
