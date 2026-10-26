import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface ScheduledReport {
  id: string; name: string; reportType: string; frequency: string;
  dayOfWeek: number | null; dayOfMonth: number | null; sendHourUtc: number;
  recipients: string; isActive: boolean; lastRunAt: string | null; createdAt: string;
}
export interface CreateScheduledReportRequest {
  name: string; reportType: string; frequency: string;
  dayOfWeek: number | null; dayOfMonth: number | null;
  sendHourUtc: number; recipients: string;
}

@Injectable({ providedIn: 'root' })
export class ScheduledReportsService {
  private http = inject(HttpClient);
  private base = API_BASE_URL;

  getAll() { return firstValueFrom(this.http.get<ScheduledReport[]>(`${this.base}/api/scheduled-reports`)); }
  create(r: CreateScheduledReportRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/scheduled-reports`, r)); }
  update(id: string, r: CreateScheduledReportRequest) { return firstValueFrom(this.http.put(`${this.base}/api/scheduled-reports/${id}`, r)); }
  toggle(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/scheduled-reports/${id}/toggle`, {})); }
  delete(id: string) { return firstValueFrom(this.http.delete(`${this.base}/api/scheduled-reports/${id}`)); }
}
