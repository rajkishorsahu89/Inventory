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

@Injectable({ providedIn: 'root' })
export class ActivityLogService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/activity-log`;

  getRecent(take = 100): Promise<ActivityLogEntry[]> {
    return firstValueFrom(this.http.get<ActivityLogEntry[]>(this.baseUrl, { params: { take } }));
  }
}
