import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface Role {
  id: string;
  name: string;
  permissionCodes: string[];
}

@Injectable({ providedIn: 'root' })
export class RolesService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/roles`;

  getAll(): Promise<Role[]> {
    return firstValueFrom(this.http.get<Role[]>(this.baseUrl));
  }

  getAllPermissionCodes(): Promise<string[]> {
    return firstValueFrom(this.http.get<string[]>(`${this.baseUrl}/permissions`));
  }

  create(name: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, { name }));
  }

  grant(roleId: string, code: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${roleId}/permissions/${encodeURIComponent(code)}`, {}), { defaultValue: undefined });
  }

  revoke(roleId: string, code: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${roleId}/permissions/${encodeURIComponent(code)}`), { defaultValue: undefined });
  }
}
