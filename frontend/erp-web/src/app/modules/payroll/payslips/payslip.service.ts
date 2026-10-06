import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface PayslipSummary {
  payrollRunId: string;
  payPeriodMonth: number;
  payPeriodYear: number;
  runStatus: string;
  runDate: string;
  netPay: number;
}

// Admin-facing payslip access for any employee, gated by Payroll.View — distinct
// from EssService's payslip methods, which are always scoped to the logged-in
// user's own employee record.
@Injectable({ providedIn: 'root' })
export class PayslipService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/payroll/payslips`;

  async getForEmployee(employeeId: string): Promise<PayslipSummary[]> {
    try {
      return await firstValueFrom(this.http.get<PayslipSummary[]>(`${this.baseUrl}/employee/${employeeId}`));
    } catch {
      return [];
    }
  }

  async downloadPdf(employeeId: string, payrollRunId: string, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/employee/${employeeId}/runs/${payrollRunId}/pdf`, { responseType: 'blob' })
    );
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  async getPdfBlobUrl(employeeId: string, payrollRunId: string): Promise<string> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/employee/${employeeId}/runs/${payrollRunId}/pdf`, { responseType: 'blob' })
    );
    return URL.createObjectURL(blob);
  }
}
