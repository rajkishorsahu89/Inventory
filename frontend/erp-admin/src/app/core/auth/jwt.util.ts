// Decodes the JWT payload client-side purely for UX (showing "who am I" in the
// shell). This is never a security boundary — the server re-validates on every
// request under the AdminAuth scheme; a tampered client-side claim can't grant
// real access to anything.
export interface DecodedToken {
  platform_staff?: string;
  [claim: string]: string | undefined;
}

const EMAIL_CLAIM = 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress';
const NAME_IDENTIFIER_CLAIM = 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier';

export function decodeJwt(token: string): DecodedToken | null {
  try {
    const payload = token.split('.')[1];
    const base64 = payload.replace(/-/g, '+').replace(/_/g, '/');
    const json = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => '%' + c.charCodeAt(0).toString(16).padStart(2, '0'))
        .join('')
    );
    return JSON.parse(json);
  } catch {
    return null;
  }
}

export function emailFromToken(decoded: DecodedToken | null): string | null {
  return decoded?.[EMAIL_CLAIM] ?? null;
}

export function staffIdFromToken(decoded: DecodedToken | null): string | null {
  return decoded?.[NAME_IDENTIFIER_CLAIM] ?? null;
}
