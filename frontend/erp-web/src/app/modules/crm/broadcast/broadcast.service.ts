import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface BroadcastCampaign {
  id: string;
  name: string;
  channel: string;
  templateId: string;
  templateName: string;
  status: 'Draft' | 'Sending' | 'Completed' | 'Failed';
  createdAt: string;
  scheduledAt: string | null;
  startedAt: string | null;
  completedAt: string | null;
  totalCount: number;
  sentCount: number;
  failedCount: number;
}

export interface BroadcastRecipient {
  id: string;
  phone: string;
  contactName: string;
  status: 'Pending' | 'Sent' | 'Failed';
  errorMessage: string | null;
  sentAt: string | null;
}

export interface RecipientInput {
  phone: string;
  contactName: string;
  contactId?: string | null;
}

export interface CreateBroadcastRequest {
  name: string;
  channel: string;
  templateId: string;
  templateName: string;
  recipients: RecipientInput[];
  scheduledAt?: string | null;
}

@Injectable({ providedIn: 'root' })
export class BroadcastService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/crm/broadcasts`;

  getAll(): Promise<BroadcastCampaign[]> {
    return firstValueFrom(this.http.get<BroadcastCampaign[]>(this.baseUrl));
  }

  create(request: CreateBroadcastRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  send(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/send`, {}));
  }

  retry(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/retry`, {}));
  }

  getRecipients(id: string): Promise<BroadcastRecipient[]> {
    return firstValueFrom(this.http.get<BroadcastRecipient[]>(`${this.baseUrl}/${id}/recipients`));
  }
}
