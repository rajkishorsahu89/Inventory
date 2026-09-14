import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface OrganisationComplianceProfile {
  pan: string | null;
  tan: string | null;
  registeredAddress: string | null;
}

export interface UpdateComplianceProfileRequest {
  pan: string | null;
  tan: string | null;
  registeredAddress: string | null;
}

@Injectable({ providedIn: 'root' })
export class ComplianceProfileService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/organisation/compliance-profile`;

  async get(): Promise<OrganisationComplianceProfile> {
    try {
      return await firstValueFrom(this.http.get<OrganisationComplianceProfile>(this.baseUrl));
    } catch {
      return { pan: null, tan: null, registeredAddress: null };
    }
  }

  update(request: UpdateComplianceProfileRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(this.baseUrl, request));
  }
}
