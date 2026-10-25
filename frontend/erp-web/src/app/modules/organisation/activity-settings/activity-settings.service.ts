import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface ActivitySettings {
  activityMonitoringEnabled: boolean;
  activityWatchSyncEnabled: boolean;
}

@Injectable({ providedIn: 'root' })
export class ActivitySettingsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/organisation/activity-settings`;

  get(): Promise<ActivitySettings> {
    return firstValueFrom(this.http.get<ActivitySettings>(this.baseUrl));
  }

  update(request: ActivitySettings): Promise<void> {
    return firstValueFrom(this.http.put<void>(this.baseUrl, request));
  }
}
