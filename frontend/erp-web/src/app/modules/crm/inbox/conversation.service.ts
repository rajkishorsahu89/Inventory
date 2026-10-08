import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface ConversationDto {
  id: string;
  channel: 'WhatsApp' | 'Email' | 'Instagram';
  status: 'Open' | 'Pending' | 'Closed';
  externalId: string;
  contactName: string;
  contactCompany?: string;
  leadId?: string;
  contactId?: string;
  createdAt: string;
  lastMessageAt: string;
  unreadCount: number;
  lastMessagePreview: string;
  assignedAgentId?: string;
  assignedAgentName?: string;
}

export interface MessageDto {
  id: string;
  direction: 'Inbound' | 'Outbound';
  body: string;
  senderName: string;
  sentAt: string;
}

export interface ConversationDetailDto extends ConversationDto {
  messages: MessageDto[];
}

@Injectable({ providedIn: 'root' })
export class ConversationService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/crm/conversations`;

  getAll(): Promise<ConversationDto[]> {
    return firstValueFrom(this.http.get<ConversationDto[]>(this.base));
  }

  getById(id: string): Promise<ConversationDetailDto> {
    return firstValueFrom(this.http.get<ConversationDetailDto>(`${this.base}/${id}`));
  }

  sendMessage(conversationId: string, body: string): Promise<MessageDto> {
    return firstValueFrom(
      this.http.post<MessageDto>(`${this.base}/${conversationId}/messages`, { body }),
    );
  }

  close(conversationId: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${this.base}/${conversationId}/close`, {}),
    );
  }

  assign(conversationId: string, agentId: string | null, agentName: string | null): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${this.base}/${conversationId}/assign`, { agentId, agentName }),
    );
  }
}
