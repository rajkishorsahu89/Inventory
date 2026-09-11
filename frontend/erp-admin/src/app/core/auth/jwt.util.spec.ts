import { decodeJwt, emailFromToken } from './jwt.util';

const EMAIL_CLAIM = 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress';

function base64UrlEncode(value: unknown): string {
  const json = JSON.stringify(value);
  const base64 = btoa(unescape(encodeURIComponent(json)));
  return base64.replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function makeToken(payload: Record<string, unknown>): string {
  return `header.${base64UrlEncode(payload)}.signature`;
}

describe('decodeJwt', () => {
  it('decodes a well-formed token payload', () => {
    const token = makeToken({ platform_staff: 'true', staff_role: 'SuperAdmin' });

    expect(decodeJwt(token)).toEqual({ platform_staff: 'true', staff_role: 'SuperAdmin' });
  });

  it('returns null for a token with no payload segment', () => {
    expect(decodeJwt('not-a-jwt')).toBeNull();
  });

  it('returns null for a token whose payload is not valid base64', () => {
    expect(decodeJwt('header.!!!notbase64!!!.signature')).toBeNull();
  });
});

describe('emailFromToken', () => {
  it('extracts the email claim', () => {
    const decoded = { [EMAIL_CLAIM]: 'staff@platform.local' };

    expect(emailFromToken(decoded)).toBe('staff@platform.local');
  });

  it('returns null when the claim is missing', () => {
    expect(emailFromToken({})).toBeNull();
  });

  it('returns null when decoded is null', () => {
    expect(emailFromToken(null)).toBeNull();
  });
});
