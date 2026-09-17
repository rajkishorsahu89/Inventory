import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface PriorEmployerIncome {
  id: string;
  employeeId: string;
  financialYearStartYear: number;
  employerName: string;
  incomeEarned: number;
  taxDeducted: number;
  status: string;
  submittedAt: string;
  rejectionReason: string | null;
}

export interface AddPriorEmployerIncomeForEmployeeRequest {
  employeeId: string;
  financialYearStartYear: number;
  employerName: string;
  incomeEarned: number;
  taxDeducted: number;
}

// Admin-facing verification queue + direct-add path, gated by
// PriorEmployerIncome.View/PriorEmployerIncome.Manage — distinct from EssService's
// prior-employer-income methods, which are always scoped to the logged-in user's
// own employee record.
@Injectable({ providedIn: 'root' })
export class PriorEmployerIncomeService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/tax/prior-employer-incomes`;

  getPending(): Promise<PriorEmployerIncome[]> {
    return firstValueFrom(this.http.get<PriorEmployerIncome[]>(`${this.baseUrl}/pending`));
  }

  addForEmployee(request: AddPriorEmployerIncomeForEmployeeRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  verify(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/verify`, {}));
  }

  reject(id: string, reason: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/reject`, { reason }));
  }
}
