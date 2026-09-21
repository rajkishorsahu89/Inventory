import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export type StaffRole = 'Support' | 'SuperAdmin';

export interface StaffUser {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  createdAt: string;
  isActive: boolean;
  role: StaffRole;
}

export interface InviteStaffRequest {
  email: string;
  firstName: string;
  lastName: string;
  password: string;
  role: StaffRole;
}

@Injectable({ providedIn: 'root' })
export class StaffService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/admin/staff`;

  list(): Promise<StaffUser[]> {
    return firstValueFrom(this.http.get<StaffUser[]>(this.baseUrl));
  }

  invite(request: InviteStaffRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  changePassword(currentPassword: string, newPassword: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/change-password`, { currentPassword, newPassword }));
  }

  deactivate(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/deactivate`, {}));
  }

  reactivate(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/reactivate`, {}));
  }
}
