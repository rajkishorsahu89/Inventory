import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface InboxSettingDto {
  channel: 'WhatsApp' | 'Email' | 'Instagram';
  isEnabled: boolean;
  accessToken?: string;
  appSecret?: string;
  webhookVerifyToken?: string;
  phoneNumberId?: string;
  pageId?: string;
  smtpHost?: string;
  smtpPort?: number;
  smtpUseSsl: boolean;
  smtpUser?: string;
  smtpPassword?: string;
  fromAddress?: string;
  fromName?: string;
}

export interface SaveInboxSettingRequest {
  isEnabled: boolean;
  accessToken?: string;
  appSecret?: string;
  webhookVerifyToken?: string;
  phoneNumberId?: string;
  pageId?: string;
  smtpHost?: string;
  smtpPort?: number;
  smtpUseSsl: boolean;
  smtpUser?: string;
  smtpPassword?: string;
  fromAddress?: string;
  fromName?: string;
}

@Injectable({ providedIn: 'root' })
export class InboxSettingsService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/crm/inbox-settings`;

  getAll(): Promise<InboxSettingDto[]> {
    return firstValueFrom(this.http.get<InboxSettingDto[]>(this.base));
  }

  save(channel: string, req: SaveInboxSettingRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/${channel}`, req));
  }
}
