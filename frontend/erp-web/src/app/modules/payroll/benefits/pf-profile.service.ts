import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface PfProfile {
  id: string;
  employeeId: string;
  uan: string;
  pfApplicable: boolean;
  pensionApplicable: boolean;
  voluntaryPfPercentage: number;
  effectiveFrom: string;
  effectiveTo: string | null;
}

export interface EnrolInPfRequest {
  employeeId: string;
  uan: string;
  pensionApplicable: boolean;
  voluntaryPfPercentage: number;
  effectiveFrom: string;
}

export interface UpdatePfProfileRequest {
  uan: string;
  pensionApplicable: boolean;
  voluntaryPfPercentage: number;
  effectiveFrom: string;
}

@Injectable({ providedIn: 'root' })
export class PfProfileService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/benefits/pf-profiles`;

  getAll(): Promise<PfProfile[]> {
    return firstValueFrom(this.http.get<PfProfile[]>(this.baseUrl));
  }

  async getByEmployeeId(employeeId: string): Promise<PfProfile | null> {
    try {
      return await firstValueFrom(this.http.get<PfProfile>(`${this.baseUrl}/${employeeId}`));
    } catch {
      return null;
    }
  }

  enrol(request: EnrolInPfRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(employeeId: string, request: UpdatePfProfileRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${employeeId}`, request));
  }

  optOut(employeeId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${employeeId}/opt-out`, {}));
  }
}
