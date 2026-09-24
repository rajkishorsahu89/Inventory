import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface ActivityLogEntry {
  id: string;
  action: string;
  details: string;
  actorName: string;
  actorEmail: string;
  occurredAt: string;
}

export interface ActivityLogFilters {
  from?: string;
  to?: string;
  action?: string;
  actorUserId?: string;
}

@Injectable({ providedIn: 'root' })
export class ActivityLogService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/activity-log`;

  getRecent(filters: ActivityLogFilters = {}, take = 100): Promise<ActivityLogEntry[]> {
    return firstValueFrom(
      this.http.get<ActivityLogEntry[]>(this.baseUrl, { params: this.toParams(filters, take) }),
    );
  }

  getDistinctActions(): Promise<string[]> {
    return firstValueFrom(this.http.get<string[]>(`${this.baseUrl}/actions`));
  }

  async downloadCsv(filters: ActivityLogFilters = {}): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/export.csv`, { params: this.toParams(filters), responseType: 'blob' }),
    );
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = 'Activity-Log.csv';
    link.click();
    URL.revokeObjectURL(url);
  }

  private toParams(filters: ActivityLogFilters, take?: number): Record<string, string | number> {
    const params: Record<string, string | number> = {};
    if (take) params['take'] = take;
    if (filters.from) params['from'] = filters.from;
    if (filters.to) params['to'] = filters.to;
    if (filters.action) params['action'] = filters.action;
    if (filters.actorUserId) params['actorUserId'] = filters.actorUserId;
    return params;
  }
}
