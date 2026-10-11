import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';
import { AiReport, AiReportRequest, AiSummary, AiSummarizeRequest } from './ai-report.types';

@Injectable({ providedIn: 'root' })
export class AiReportService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/ai`;

  generateReport(request: Omit<AiReportRequest, 'mode'>): Promise<AiReport> {
    return firstValueFrom(
      this.http.post<AiReport>(`${this.baseUrl}/report`, { ...request, mode: 'report' }),
    );
  }

  summarizeSection(request: AiSummarizeRequest): Promise<AiSummary> {
    return firstValueFrom(
      this.http.post<AiSummary>(`${this.baseUrl}/report`, { ...request, mode: 'summary' }),
    );
  }
}
