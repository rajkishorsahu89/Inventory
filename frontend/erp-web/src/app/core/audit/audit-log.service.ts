import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export interface AuditChange {
  field: string;
  oldValue: string | null;
  newValue: string | null;
}

export interface AuditLogEntry {
  id: string;
  entityType: string;
  entityId: string;
  entityLabel: string | null;
  action: string;
  performedBy: string;
  performedAt: string;
  changes: AuditChange[] | null;
  metadata: Record<string, unknown> | null;
}

@Injectable({ providedIn: 'root' })
export class AuditLogService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/audit`;

  getAll(params?: { entityType?: string; take?: number; skip?: number }): Promise<AuditLogEntry[]> {
    return firstValueFrom(
      this.http.get<AuditLogEntry[]>(this.base, {
        params: (params ?? {}) as Record<string, string | number>,
      }),
    );
  }

  getForRecord(entityType: string, entityId: string): Promise<AuditLogEntry[]> {
    return firstValueFrom(
      this.http.get<AuditLogEntry[]>(`${this.base}/${entityType}/${entityId}`),
    );
  }
}
