import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export interface Announcement {
  id: string;
  title: string;
  body: string;
  publishedByUserId: string;
  publishedAt: string;
  expiresOn: string | null;
}

export interface PublishAnnouncementRequest {
  title: string;
  body: string;
  expiresOn: string | null;
}

@Injectable({ providedIn: 'root' })
export class AnnouncementService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/announcements`;

  getActive(): Promise<Announcement[]> {
    return firstValueFrom(this.http.get<Announcement[]>(this.baseUrl));
  }

  getAll(): Promise<Announcement[]> {
    return firstValueFrom(this.http.get<Announcement[]>(`${this.baseUrl}/all`));
  }

  publish(request: PublishAnnouncementRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: PublishAnnouncementRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }
}
