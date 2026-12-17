import { describe, expect, it } from 'vitest';
import { decodeJwt } from './jwt';

function makeToken(payload: object): string {
  const encode = (o: object) =>
    btoa(JSON.stringify(o))
      .replace(/=+$/, '')
      .replace(/\+/g, '-')
      .replace(/\//g, '_');
  return `${encode({ alg: 'none' })}.${encode(payload)}.sig`;
}

describe('decodeJwt()', () => {
  it('should return the claims of a well-formed token', () => {
    const claims = decodeJwt(
      makeToken({ sub: '1', 'cognito:groups': ['Admin'] }),
    );
    expect(claims['sub']).toBe('1');
    expect(claims['cognito:groups']).toEqual(['Admin']);
  });

  it('should throw when the token does not have three parts', () => {
    expect(() => decodeJwt('not-a-jwt')).toThrow('Malformed JWT.');
  });
});
