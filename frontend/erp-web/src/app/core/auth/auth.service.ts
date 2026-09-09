import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';
import { decodeJwt, userIdFromToken } from './jwt.util';

const TOKEN_STORAGE_KEY = 'erp_access_token';
const ORG_NAME_STORAGE_KEY = 'erp_organisation_name';

export interface SignUpRequest {
  organisationName: string;
  planCode: string;
}

interface SignUpResponse {
  access_token: string;
  organisationId: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  private readonly tokenSignal = signal<string | null>(localStorage.getItem(TOKEN_STORAGE_KEY));

  // The backend never hands this back (no GET /api/organisation exists yet) — it's
  // captured client-side at the moment of signup, since that's the one point we
  // actually have it. Falls back to a generic label for tokens issued any other way
  // (dev token endpoint, or a page load before this was added).
  private readonly organisationNameSignal = signal<string | null>(localStorage.getItem(ORG_NAME_STORAGE_KEY));

  readonly token = this.tokenSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.tokenSignal() !== null);
  readonly claims = computed(() => {
    const token = this.tokenSignal();
    return token ? decodeJwt(token) : null;
  });
  readonly userId = computed(() => userIdFromToken(this.claims()));
  readonly organisationId = computed(() => this.claims()?.['tid'] ?? null);
  readonly organisationName = computed(() => this.organisationNameSignal() ?? 'Your organisation');

  async signUp(request: SignUpRequest): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<SignUpResponse>(`${API_BASE_URL}/api/signup`, request)
    );
    this.setToken(response.access_token);
    this.setOrganisationName(request.organisationName);
  }

  setToken(token: string): void {
    localStorage.setItem(TOKEN_STORAGE_KEY, token);
    this.tokenSignal.set(token);
  }

  setOrganisationName(name: string): void {
    localStorage.setItem(ORG_NAME_STORAGE_KEY, name);
    this.organisationNameSignal.set(name);
  }

  logout(): void {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
    localStorage.removeItem(ORG_NAME_STORAGE_KEY);
    this.tokenSignal.set(null);
    this.organisationNameSignal.set(null);
  }
}
