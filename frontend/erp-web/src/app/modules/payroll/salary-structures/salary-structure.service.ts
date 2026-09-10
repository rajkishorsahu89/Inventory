import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface SalaryStructure {
  id: string;
  employeeId: string;
  basic: number;
  hra: number;
  specialAllowance: number;
  gross: number;
  effectiveFrom: string;
}

export interface SetSalaryStructureRequest {
  employeeId: string;
  basic: number;
  hra: number;
  specialAllowance: number;
  effectiveFrom: string;
}

@Injectable({ providedIn: 'root' })
export class SalaryStructureService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/payroll/salary-structures`;

  getAll(): Promise<SalaryStructure[]> {
    return firstValueFrom(this.http.get<SalaryStructure[]>(this.baseUrl));
  }

  async getByEmployeeId(employeeId: string): Promise<SalaryStructure | null> {
    try {
      return await firstValueFrom(this.http.get<SalaryStructure>(`${this.baseUrl}/${employeeId}`));
    } catch {
      return null;
    }
  }

  set(request: SetSalaryStructureRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }
}
