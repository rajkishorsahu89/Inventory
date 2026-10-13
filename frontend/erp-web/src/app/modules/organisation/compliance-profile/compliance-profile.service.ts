import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface OrganisationComplianceProfile {
  logoUrl: string | null;
  pan: string | null;
  tan: string | null;
  cin: string | null;
  gstin: string | null;
  pfEstablishmentCode: string | null;
  esiEmployerCode: string | null;
  authorizedSignatory: string | null;
  authorizedSignatoryDesignation: string | null;
  registeredAddress: string | null;
  defaultGstPct: number | null;
}

export interface UpdateComplianceProfileRequest {
  pan: string | null;
  tan: string | null;
  cin: string | null;
  gstin: string | null;
  pfEstablishmentCode: string | null;
  esiEmployerCode: string | null;
  authorizedSignatory: string | null;
  authorizedSignatoryDesignation: string | null;
  registeredAddress: string | null;
  defaultGstPct: number | null;
}

@Injectable({ providedIn: 'root' })
export class ComplianceProfileService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/organisation/compliance-profile`;

  async get(): Promise<OrganisationComplianceProfile> {
    try {
      return await firstValueFrom(this.http.get<OrganisationComplianceProfile>(this.baseUrl));
    } catch {
      return {
        logoUrl: null, pan: null, tan: null, cin: null, gstin: null,
        pfEstablishmentCode: null, esiEmployerCode: null,
        authorizedSignatory: null, authorizedSignatoryDesignation: null,
        registeredAddress: null, defaultGstPct: null,
      };
    }
  }

  update(request: UpdateComplianceProfileRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(this.baseUrl, request));
  }

  uploadLogo(file: File): Promise<{ logoUrl: string }> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(this.http.post<{ logoUrl: string }>(`${this.baseUrl}/logo`, form));
  }

  deleteLogo(): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/logo`));
  }
}
