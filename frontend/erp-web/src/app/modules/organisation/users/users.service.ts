import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';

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
  private readonly base = '/api/users';

  getUsers(): Promise<OrgUser[]> { return firstValueFrom(this.http.get<OrgUser[]>(this.base)); }
  invite(r: InviteUserRequest): Promise<string> { return firstValueFrom(this.http.post<string>(this.base, r)); }
  getModuleAccess(id: string): Promise<string[]> { return firstValueFrom(this.http.get<string[]>(`${this.base}/${id}/module-access`)); }
  setModuleAccess(id: string, moduleCodes: string[]): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/${id}/module-access`, { moduleCodes }), { defaultValue: undefined }); }
  changeRole(id: string, role: string): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/${id}/role`, { role }), { defaultValue: undefined }); }
  resetPassword(id: string, newPassword: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/${id}/reset-password`, { newPassword }), { defaultValue: undefined }); }
  deactivate(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/${id}/deactivate`, {}), { defaultValue: undefined }); }
  reactivate(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/${id}/reactivate`, {}), { defaultValue: undefined }); }
  setBranchScope(id: string, branchIds: string[]): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/${id}/branch-scope`, { branchIds }), { defaultValue: undefined }); }
}
