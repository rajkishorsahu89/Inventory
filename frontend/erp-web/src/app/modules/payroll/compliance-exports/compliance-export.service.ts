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

  private triggerDownload(blob: Blob, fileName: string): void {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }
}
