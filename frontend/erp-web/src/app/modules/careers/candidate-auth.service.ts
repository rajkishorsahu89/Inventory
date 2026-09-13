import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

const CANDIDATE_TOKEN_KEY = 'erp_candidate_token';

// A separate, parallel session from AuthService (org-user staff) — its own
// storage key so the two can never collide or clobber each other, since a person
// could plausibly have both an org-user session (as staff) and a candidate
// session (as an applicant) open in the same browser at once.
@Injectable({ providedIn: 'root' })
export class CandidateAuthService {
  private readonly http = inject(HttpClient);

  private readonly tokenSignal = signal<string | null>(localStorage.getItem(CANDIDATE_TOKEN_KEY));
  readonly token = this.tokenSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.tokenSignal() !== null);

  requestLoginLink(organisationId: string, email: string): Promise<{ message: string }> {
    return firstValueFrom(
      this.http.post<{ message: string }>(`${API_BASE_URL}/api/public/careers/${organisationId}/login/request`, { email })
    );
  }

  async verifyLoginToken(organisationId: string, token: string): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<{ access_token: string }>(`${API_BASE_URL}/api/public/careers/${organisationId}/login/verify`, { token })
    );
    this.setToken(response.access_token);
  }

  setToken(token: string): void {
    localStorage.setItem(CANDIDATE_TOKEN_KEY, token);
    this.tokenSignal.set(token);
  }

  logout(): void {
    localStorage.removeItem(CANDIDATE_TOKEN_KEY);
    this.tokenSignal.set(null);
  }
}
