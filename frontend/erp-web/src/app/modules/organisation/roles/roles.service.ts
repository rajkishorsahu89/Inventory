import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';

export interface OrgRole {
  id: string;
  name: string;
  permissionCodes: string[];
}

@Injectable({ providedIn: 'root' })
export class RolesService {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/roles';

  getRoles(): Promise<OrgRole[]> { return firstValueFrom(this.http.get<OrgRole[]>(this.base)); }
  getAllPermissions(): Promise<string[]> { return firstValueFrom(this.http.get<string[]>(`${this.base}/permissions`)); }
  createRole(name: string): Promise<string> { return firstValueFrom(this.http.post<string>(this.base, { name })); }
  grantPermission(roleId: string, code: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/${roleId}/permissions/${code}`, {}), { defaultValue: undefined }); }
  revokePermission(roleId: string, code: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/${roleId}/permissions/${code}`), { defaultValue: undefined }); }
}
