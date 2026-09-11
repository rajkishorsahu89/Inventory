import { decodeJwt, userIdFromToken } from './jwt.util';

const NAME_IDENTIFIER_CLAIM = 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier';

function base64UrlEncode(value: unknown): string {
  const json = JSON.stringify(value);
  const base64 = btoa(unescape(encodeURIComponent(json)));
  return base64.replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

// Only the payload segment matters to decodeJwt — header/signature are never
// validated client-side (the server does that), so any placeholder works here.
function makeToken(payload: Record<string, unknown>): string {
  return `header.${base64UrlEncode(payload)}.signature`;
}

describe('decodeJwt', () => {
  it('decodes a well-formed token payload', () => {
    const token = makeToken({ tid: 'org-1', foo: 'bar' });

    expect(decodeJwt(token)).toEqual({ tid: 'org-1', foo: 'bar' });
  });

  it('returns null for a token with no payload segment', () => {
    expect(decodeJwt('not-a-jwt')).toBeNull();
  });

  it('returns null for a token whose payload is not valid base64', () => {
    expect(decodeJwt('header.!!!notbase64!!!.signature')).toBeNull();
  });

  it('returns null for a token whose payload is not valid JSON', () => {
    const notJson = btoa('this is not json').replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');

    expect(decodeJwt(`header.${notJson}.signature`)).toBeNull();
  });

  it('decodes unicode characters in claims correctly', () => {
    const token = makeToken({ name: 'Aśha Rāo' });

    expect(decodeJwt(token)?.['name']).toBe('Aśha Rāo');
  });
});

describe('userIdFromToken', () => {
  it('extracts the NameIdentifier claim', () => {
    const decoded = { [NAME_IDENTIFIER_CLAIM]: 'user-123' };

    expect(userIdFromToken(decoded)).toBe('user-123');
  });

  it('returns null when the claim is missing', () => {
    expect(userIdFromToken({})).toBeNull();
  });

  it('returns null when decoded is null', () => {
    expect(userIdFromToken(null)).toBeNull();
  });
});
