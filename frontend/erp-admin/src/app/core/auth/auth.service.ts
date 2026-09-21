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
}

interface AdminAuthResponse {
  access_token: string;
  staffUserId: string;
}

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

  async logIn(request: AdminLoginRequest): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<AdminAuthResponse>(`${API_BASE_URL}/api/admin/auth/login`, request)
    );
    this.setToken(response.access_token);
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
