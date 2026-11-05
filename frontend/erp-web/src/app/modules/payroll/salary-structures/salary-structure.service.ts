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
  ltaAllowance: number;
  mobileAllowance: number;
  petrolAllowance: number;
  driverAllowance: number;
  professionalImprovementAllowance: number;
  internetAllowance: number;
  mealAllowance: number;
  employerPfRatePct: number;
  npsEmployerContributionPct: number;
}

export interface SetSalaryStructureRequest {
  employeeId: string;
  basic: number;
  hra: number;
  specialAllowance: number;
  effectiveFrom: string;
  ltaAllowance: number;
  mobileAllowance: number;
  petrolAllowance: number;
  driverAllowance: number;
  professionalImprovementAllowance: number;
  internetAllowance: number;
  mealAllowance: number;
  employerPfRatePct: number;
  npsEmployerContributionPct: number;
}

export interface SalaryArrearsMonth {
  month: number;
  year: number;
  paidGross: number;
  currentGross: number;
  arrears: number;
}

export interface SalaryArrears {
  totalArrears: number;
  months: SalaryArrearsMonth[];
}

export interface SalaryRevisionRequest {
  id: string;
  employeeId: string;
  requestedByUserId: string;
  currentBasic: number;
  currentHra: number;
  currentSpecialAllowance: number;
  currentGross: number;
  proposedBasic: number;
  proposedHra: number;
  proposedSpecialAllowance: number;
  proposedGross: number;
  effectiveFrom: string;
  reason: string;
  status: string;
  requestedAt: string;
  decidedBy: string | null;
  decidedAt: string | null;
  rejectionReason: string | null;
}

export interface RequestSalaryRevisionRequest {
  employeeId: string;
  proposedBasic: number;
  proposedHra: number;
  proposedSpecialAllowance: number;
  effectiveFrom: string;
  reason: string;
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

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }

  getArrears(employeeId: string, effectiveFrom: string): Promise<SalaryArrears> {
    return firstValueFrom(this.http.get<SalaryArrears>(`${this.baseUrl}/${employeeId}/arrears`, {
      params: { effectiveFrom },
    }));
  }

  getPendingRevisions(): Promise<SalaryRevisionRequest[]> {
    return firstValueFrom(this.http.get<SalaryRevisionRequest[]>(`${this.baseUrl}/revisions/pending`));
  }

  getAllRevisions(): Promise<SalaryRevisionRequest[]> {
    return firstValueFrom(this.http.get<SalaryRevisionRequest[]>(`${this.baseUrl}/revisions`));
  }

  getRevisionsForEmployee(employeeId: string): Promise<SalaryRevisionRequest[]> {
    return firstValueFrom(this.http.get<SalaryRevisionRequest[]>(`${this.baseUrl}/${employeeId}/revisions`));
  }

  approveRevision(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/revisions/${id}/approve`, {}));
  }

  rejectRevision(id: string, rejectionReason: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/revisions/${id}/reject`, { rejectionReason }));
  }
}
