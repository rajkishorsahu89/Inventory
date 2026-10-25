import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';
import { decodeJwt, emailFromToken, userIdFromToken } from './jwt.util';

const TOKEN_STORAGE_KEY = 'erp_access_token';
const ORG_NAME_STORAGE_KEY = 'erp_organisation_name';
const EMAIL_STORAGE_KEY = 'erp_user_email';

export interface SignUpRequest {
  organisationName: string;
  planCode: string;
  email: string;
  password: string;
  firstName: string;
  lastName: string;
}

export interface LoginRequest {
  email: string;
  password: string;
  code?: string;
}

// Correct password, one more step — not a failure, so the server returns 200 with
// no access_token rather than an error the unauthorizedInterceptor would catch and
// redirect away from the login form for.
interface MfaRequiredResponse {
  mfaRequired: true;
}

interface AuthResponse {
  access_token: string;
  organisationId: string;
  organisationName?: string;
}

export type LoginResult = { mfaRequired: true } | { mfaRequired: false };

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  private readonly tokenSignal = signal<string | null>(localStorage.getItem(TOKEN_STORAGE_KEY));

  // The backend only hands this back on login (not signup, where it's the value
  // the form itself just submitted) — captured client-side either way, since
  // there's still no GET /api/organisation/name for a page load with neither.
  private readonly organisationNameSignal = signal<string | null>(localStorage.getItem(ORG_NAME_STORAGE_KEY));
  private readonly emailSignal = signal<string | null>(localStorage.getItem(EMAIL_STORAGE_KEY));

  readonly token = this.tokenSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.tokenSignal() !== null);
  readonly claims = computed(() => {
    const token = this.tokenSignal();
    return token ? decodeJwt(token) : null;
  });
  readonly userId = computed(() => userIdFromToken(this.claims()));
  // Falls back to localStorage so the email is available for existing sessions
  // that predate the email JWT claim (added Oct 2026).
  readonly email = computed(() => emailFromToken(this.claims()) ?? this.emailSignal());
  readonly organisationId = computed(() => this.claims()?.['tid'] ?? null);
  readonly organisationName = computed(() => this.organisationNameSignal() ?? 'Your organisation');

  async signUp(request: SignUpRequest): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<AuthResponse>(`${API_BASE_URL}/api/signup`, request)
    );
    this.setToken(response.access_token);
    this.setOrganisationName(request.organisationName);
    this.setEmail(request.email);
  }

  async logIn(request: LoginRequest): Promise<LoginResult> {
    const response = await firstValueFrom(
      this.http.post<AuthResponse | MfaRequiredResponse>(`${API_BASE_URL}/api/login`, request)
    );

    if ('mfaRequired' in response) {
      return { mfaRequired: true };
    }

    this.setToken(response.access_token);
    this.setOrganisationName(response.organisationName ?? 'Your organisation');
    this.setEmail(request.email);
    return { mfaRequired: false };
  }

  setToken(token: string): void {
    localStorage.setItem(TOKEN_STORAGE_KEY, token);
    this.tokenSignal.set(token);
  }

  setOrganisationName(name: string): void {
    localStorage.setItem(ORG_NAME_STORAGE_KEY, name);
    this.organisationNameSignal.set(name);
  }

  setEmail(email: string): void {
    localStorage.setItem(EMAIL_STORAGE_KEY, email);
    this.emailSignal.set(email);
  }

  logout(): void {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
    localStorage.removeItem(ORG_NAME_STORAGE_KEY);
    localStorage.removeItem(EMAIL_STORAGE_KEY);
    this.tokenSignal.set(null);
    this.organisationNameSignal.set(null);
    this.emailSignal.set(null);
  }
}
