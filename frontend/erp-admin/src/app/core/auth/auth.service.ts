import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';
import { decodeJwt, emailFromToken, staffIdFromToken } from './jwt.util';

// Deliberately its own storage key, separate origin/port from erp-web in dev, and
// backed by a different JWT scheme (AdminAuth) server-side — a staff session and a
// customer-org session never overlap.
const TOKEN_STORAGE_KEY = 'erp_admin_access_token';

export interface AdminLoginRequest {
  email: string;
  password: string;
  code?: string;
}

// Correct password, one more step — not a failure, so the server returns 200 with
// no access_token rather than an error the unauthorizedInterceptor would catch and
// redirect away from the login form for. Mirrors erp-web's AuthService.
interface MfaRequiredResponse {
  mfaRequired: true;
}

interface AdminAuthResponse {
  access_token: string;
  staffUserId: string;
}

export type AdminLoginResult = { mfaRequired: true } | { mfaRequired: false };

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  private readonly tokenSignal = signal<string | null>(localStorage.getItem(TOKEN_STORAGE_KEY));

  readonly token = this.tokenSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.tokenSignal() !== null);
  readonly claims = computed(() => {
    const token = this.tokenSignal();
    return token ? decodeJwt(token) : null;
  });
  readonly staffEmail = computed(() => emailFromToken(this.claims()));
  readonly staffId = computed(() => staffIdFromToken(this.claims()));
  readonly staffRole = computed(() => this.claims()?.['staff_role'] ?? null);
  readonly isSuperAdmin = computed(() => this.staffRole() === 'SuperAdmin');

  async logIn(request: AdminLoginRequest): Promise<AdminLoginResult> {
    const response = await firstValueFrom(
      this.http.post<AdminAuthResponse | MfaRequiredResponse>(`${API_BASE_URL}/api/admin/auth/login`, request)
    );

    if ('mfaRequired' in response) {
      return { mfaRequired: true };
    }

    this.setToken(response.access_token);
    return { mfaRequired: false };
  }

  setToken(token: string): void {
    localStorage.setItem(TOKEN_STORAGE_KEY, token);
    this.tokenSignal.set(token);
  }

  logout(): void {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
    this.tokenSignal.set(null);
  }
}
