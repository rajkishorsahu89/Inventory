import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export interface UserProfile {
  firstName: string;
  lastName: string;
  email: string;
  designation?: string | null;
}

export interface UserSession {
  id: string;
  deviceLabel: string | null;
  ipAddress: string | null;
  createdAt: string;
  lastSeenAt: string;
  expiresAt: string;
  isCurrent: boolean;
}

@Injectable({ providedIn: 'root' })
export class AccountService {
  private readonly http = inject(HttpClient);

  getProfile(): Promise<UserProfile> {
    return firstValueFrom(this.http.get<UserProfile>(`${API_BASE_URL}/api/me/profile`));
  }

  changePassword(currentPassword: string, newPassword: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${API_BASE_URL}/api/me/change-password`, { currentPassword, newPassword }),
    );
  }

  getSessions(): Promise<UserSession[]> {
    return firstValueFrom(this.http.get<UserSession[]>(`${API_BASE_URL}/api/me/sessions`));
  }

  revokeSession(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${API_BASE_URL}/api/me/sessions/${id}`));
  }

  revokeOtherSessions(): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${API_BASE_URL}/api/me/sessions/revoke-others`, {}));
  }
}
