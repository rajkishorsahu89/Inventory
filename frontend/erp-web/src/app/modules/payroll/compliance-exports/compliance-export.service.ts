import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

// Indian statutory compliance exports (Form 16, Form 24Q, ...), gated by
// TaxCompliance.Export. Every export is a generate-on-demand PDF/file download —
// nothing is persisted server-side, matching the payslip PDF pattern.
@Injectable({ providedIn: 'root' })
export class ComplianceExportService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/compliance-exports`;
  private readonly benefitsBaseUrl = `${API_BASE_URL}/api/benefits/compliance-exports`;
  private readonly payrollBaseUrl = `${API_BASE_URL}/api/payroll/compliance-exports`;

  async downloadForm16(employeeId: string, financialYearStartYear: number, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/form16/employee/${employeeId}/fy/${financialYearStartYear}`, { responseType: 'blob' }),
    );
    this.triggerDownload(blob, fileName);
  }

  async downloadForm24Q(financialYearStartYear: number, quarter: number, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/form24q/fy/${financialYearStartYear}/quarter/${quarter}`, { responseType: 'blob' }),
    );
    this.triggerDownload(blob, fileName);
  }

  // Gated by PfEcr.Export, not TaxCompliance.Export — a distinct BENEFITS-module
  // endpoint, unlike Form 16/24Q above (TAX-module).
  async downloadPfEcr(month: number, year: number, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.benefitsBaseUrl}/pf-ecr/month/${month}/year/${year}`, { responseType: 'blob' }),
    );
    this.triggerDownload(blob, fileName);
  }

  // Gated by EsiReturn.Export, also a BENEFITS-module endpoint.
  async downloadEsiReturn(financialYearStartYear: number, half: number, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.benefitsBaseUrl}/esi-return/fy/${financialYearStartYear}/half/${half}`, { responseType: 'blob' }),
    );
    this.triggerDownload(blob, fileName);
  }

  async downloadTdsChallan(month: number, year: number, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/tds-challan/month/${month}/year/${year}`, { responseType: 'blob' }),
    );
    this.triggerDownload(blob, fileName);
  }

  // Gated by SalaryBankFile.Export, a PAYROLL-module endpoint — scoped to one
  // Completed payroll run, not a month/year period like the exports above.
  async downloadSalaryBankFile(payrollRunId: string, fileName: string): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.payrollBaseUrl}/salary-bank-file/run/${payrollRunId}`, { responseType: 'blob' }),
    );
    this.triggerDownload(blob, fileName);
  }

  private triggerDownload(blob: Blob, fileName: string): void {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }
}
