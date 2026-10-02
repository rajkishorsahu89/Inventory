import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface EsiProfile {
  id: string;
  employeeId: string;
  esiNumber: string;
  esiApplicable: boolean;
  effectiveFrom: string;
  effectiveTo: string | null;
}

export interface EnrolInEsiRequest {
  employeeId: string;
  esiNumber: string;
  effectiveFrom: string;
}

export interface UpdateEsiProfileRequest {
  esiNumber: string;
  effectiveFrom: string;
}

@Injectable({ providedIn: 'root' })
export class EsiProfileService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/benefits/esi-profiles`;

  getAll(): Promise<EsiProfile[]> {
    return firstValueFrom(this.http.get<EsiProfile[]>(this.baseUrl));
  }

  async getByEmployeeId(employeeId: string): Promise<EsiProfile | null> {
    try {
      return await firstValueFrom(this.http.get<EsiProfile>(`${this.baseUrl}/${employeeId}`));
    } catch {
      return null;
    }
  }

  enrol(request: EnrolInEsiRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(employeeId: string, request: UpdateEsiProfileRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${employeeId}`, request));
  }

  optOut(employeeId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${employeeId}/opt-out`, {}));
  }
}
