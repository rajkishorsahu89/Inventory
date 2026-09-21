import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export interface StaffSession {
  id: string;
  deviceLabel: string | null;
  ipAddress: string | null;
  createdAt: string;
  lastSeenAt: string;
  expiresAt: string;
  isCurrent: boolean;
}

@Injectable({ providedIn: 'root' })
export class StaffSessionService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/admin/me/sessions`;

  getSessions(): Promise<StaffSession[]> {
    return firstValueFrom(this.http.get<StaffSession[]>(this.baseUrl));
  }

  revokeSession(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }

  revokeOtherSessions(): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/revoke-others`, {}));
  }
}
