import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export interface NotificationAction {
  label: string;
  style: 'primary' | 'danger' | 'neutral';
  postUrl?: string | null;
  link?: string | null;
}

export interface AppNotification {
  id: string;
  title: string;
  body: string;
  link: string | null;
  isRead: boolean;
  createdAt: string;
  category: string;
  actions?: NotificationAction[] | null;
}

export interface NotificationPreference {
  category: string;
  enabled: boolean;
}

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/notifications`;

  getRecent(take = 20): Promise<AppNotification[]> {
    return firstValueFrom(this.http.get<AppNotification[]>(this.baseUrl, { params: { take } }));
  }

  getUnreadCount(): Promise<number> {
    return firstValueFrom(this.http.get<number>(`${this.baseUrl}/unread-count`));
  }

  markRead(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/read`, {}));
  }

  markAllRead(): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/read-all`, {}));
  }

  getPreferences(): Promise<NotificationPreference[]> {
    return firstValueFrom(this.http.get<NotificationPreference[]>(`${this.baseUrl}/preferences`));
  }

  setPreference(category: string, enabled: boolean): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/preferences/${category}`, { enabled }));
  }
}
