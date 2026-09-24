import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface OrgUser {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  roleName: string;
  createdAt: string;
  isActive: boolean;
}

export interface InviteUserRequest {
  email: string;
  firstName: string;
  lastName: string;
  password: string;
  role: string;
}

@Injectable({ providedIn: 'root' })
export class UsersService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/users`;

  getAll(): Promise<OrgUser[]> {
    return firstValueFrom(this.http.get<OrgUser[]>(this.baseUrl));
  }

  invite(request: InviteUserRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  resetPassword(userId: string, newPassword: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${userId}/reset-password`, { newPassword }));
  }

  deactivate(userId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${userId}/deactivate`, {}));
  }

  reactivate(userId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${userId}/reactivate`, {}));
  }
}
