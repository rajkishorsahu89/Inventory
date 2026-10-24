import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface PayrollRunSummary {
  id: string;
  payPeriodMonth: number;
  payPeriodYear: number;
  status: string;
  runType: string;
  runDate: string;
  employeeCount: number;
  totalNetPay: number;
}

export interface PayrollItem {
  id: string;
  employeeId: string;
  grossPay: number;
  pfEmployeeContribution: number;
  pfEmployerContribution: number;
  pensionContribution: number;
  esiEmployeeDeduction: number;
  esiEmployerContribution: number;
  taxDeducted: number;
  professionalTaxDeducted: number;
  loanDeduction: number;
  loanId: string | null;
  reimbursementAmount: number;
  bonusAmount: number;
  gratuityAmount: number;
  leaveEncashmentAmount: number;
  lopDays: number;
  lopDeduction: number;
  netPay: number;
}

export interface PayrollRunDetail {
  id: string;
  payPeriodMonth: number;
  payPeriodYear: number;
  status: string;
  runType: string;
  reason: string | null;
  runDate: string;
  runByUserId: string;
  approvedByUserId: string | null;
  approvedAt: string | null;
  items: PayrollItem[];
}

export interface RunPayrollRequest {
  payPeriodMonth: number;
  payPeriodYear: number;
  runType?: 'Regular' | 'OffCycle' | 'FinalSettlement';
  reason?: string | null;
  employeeIds?: string[] | null;
  asOfDate?: string | null;
}

@Injectable({ providedIn: 'root' })
export class PayrollRunService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/payroll/runs`;

  getAll(): Promise<PayrollRunSummary[]> {
    return firstValueFrom(this.http.get<PayrollRunSummary[]>(this.baseUrl));
  }

  getById(id: string): Promise<PayrollRunDetail> {
    return firstValueFrom(this.http.get<PayrollRunDetail>(`${this.baseUrl}/${id}`));
  }

  run(request: RunPayrollRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  approve(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/approve`, {}));
  }

  reverse(id: string, reason: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/reverse`, { reason }));
  }

  discard(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/discard`, {}));
  }

  async downloadRegisterCsv(id: string, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${API_BASE_URL}/api/payroll/reports/register/run/${id}`, { responseType: 'blob' })
    );
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }
}
