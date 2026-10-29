import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface OrganisationProfile {
  name: string;
  logoUrl: string | null;
  timezone: string | null;
  locale: string | null;
  currency: string | null;
  phone: string | null;
  email: string | null;
  website: string | null;
}

export interface UpdateOrganisationProfileRequest {
  name: string;
  logoUrl: string | null;
  timezone: string | null;
  locale: string | null;
  currency: string | null;
  phone: string | null;
  email: string | null;
  website: string | null;
}

@Injectable({ providedIn: 'root' })
export class OrganisationProfileService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/organisation/profile`;

  get(): Promise<OrganisationProfile> {
    return firstValueFrom(this.http.get<OrganisationProfile>(this.baseUrl));
  }

  update(request: UpdateOrganisationProfileRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(this.baseUrl, request));
  }
}
