import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export interface AuditLogEntry {
  id: string;
  action: string;
  details: string;
  actorName: string;
  actorEmail: string;
  occurredAt: string;
}

export interface AuditLogParams {
  take?: number;
  skip?: number;
  from?: string;
  to?: string;
  action?: string;
}

@Injectable({ providedIn: 'root' })
export class AuditLogService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/activity-log`;

  getAll(params?: AuditLogParams): Promise<AuditLogEntry[]> {
    return firstValueFrom(
      this.http.get<AuditLogEntry[]>(this.base, { params: this.clean(params) }),
    );
  }

  getCount(params?: Omit<AuditLogParams, 'take' | 'skip'>): Promise<number> {
    return firstValueFrom(
      this.http.get<number>(`${this.base}/count`, { params: this.clean(params) }),
    );
  }

  getDistinctActions(): Promise<string[]> {
    return firstValueFrom(this.http.get<string[]>(`${this.base}/actions`));
  }

  async downloadCsv(params?: Omit<AuditLogParams, 'take' | 'skip'>): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.base}/export.csv`, { params: this.clean(params), responseType: 'blob' }),
    );
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `Audit-Log-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  }

  private clean(params?: object): Record<string, string | number> {
    if (!params) return {};
    return Object.fromEntries(
      Object.entries(params).filter(([, v]) => v !== undefined && v !== '' && v !== null),
    ) as Record<string, string | number>;
  }
}
