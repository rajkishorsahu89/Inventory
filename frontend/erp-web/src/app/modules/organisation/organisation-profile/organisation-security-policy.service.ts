import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface OrganisationSecurityPolicy {
  requireMfaForAllUsers: boolean;
  ipAllowlist: string | null;
}

@Injectable({ providedIn: 'root' })
export class OrganisationSecurityPolicyService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/organisation/security-policy`;

  get(): Promise<OrganisationSecurityPolicy> {
    return firstValueFrom(this.http.get<OrganisationSecurityPolicy>(this.baseUrl));
  }

  setMfaRequirement(requireMfaForAllUsers: boolean): Promise<void> {
    return firstValueFrom(this.http.put<void>(this.baseUrl, { requireMfaForAllUsers }));
  }

  setIpAllowlist(ipAllowlist: string | null): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/ip-allowlist`, { ipAllowlist }));
  }
}
