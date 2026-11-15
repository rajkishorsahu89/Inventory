import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface ConversationLabelDto {
  id: string;
  name: string;
  color: string;
}

export interface AgentDto {
  id: string;
  name: string;
  email: string;
}

export interface MessageSearchResultDto {
  conversationId: string;
  contactName: string;
  channel: string;
  messageId: string;
  body: string;
  sentAt: string;
  senderName: string;
  direction: string;
}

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
  lastInboundAt?: string;
  unreadCount: number;
  lastMessagePreview: string;
  assignedAgentId?: string;
  assignedAgentName?: string;
  labels?: ConversationLabelDto[];
  csatScore?: number;
  snoozeUntil?: string | null;
}

export interface MessageDto {
  id: string;
  direction: 'Inbound' | 'Outbound';
  body: string;
  senderName: string;
  sentAt: string;
  attachmentUrl?: string;
  attachmentType?: string;
  isNote?: boolean;
  deliveryStatus?: string;
}

export interface ConversationDetailDto extends ConversationDto {
  messages: MessageDto[];
  labels?: ConversationLabelDto[];
  csatScore?: number;
}

export interface WhatsAppTemplateDto {
  id: string;
  name: string;
  language: string;
  category: string;
  bodyText: string;
  isActive: boolean;
  metaTemplateId?: string | null;
  quickReplyButtons?: string[];
  lastSyncedAt?: string;
}

export interface ConversationProfileDto {
  name: string;
  email?: string;
  phone?: string;
  company?: string;
  isLead: boolean;
  leadStatus?: string;
  leadSource?: string;
  openOpportunities: number;
  lastActivityAt?: string;
}

export interface AgentWorkloadDto { agentId: string; agentName: string; open: number; pending: number; }
export interface ChannelBreakdownDto { channel: string; count: number; }
export interface DailyVolumeDto { date: string; count: number; }
export interface HourlyVolumeDto { hour: number; count: number; }

export interface InboxAnalyticsDto {
  totalConversations: number;
  openConversations: number;
  closedConversations: number;
  resolutionRate: number;
  avgFirstResponseMinutes: number;
  byChannel: ChannelBreakdownDto[];
  dailyTrend: DailyVolumeDto[];
  hourlyHeatmap: HourlyVolumeDto[];
}

@Injectable({ providedIn: 'root' })
export class ConversationService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/crm/conversations`;

  getAll(search?: string): Promise<ConversationDto[]> {
    const qs = search ? `?q=${encodeURIComponent(search)}` : '';
    return firstValueFrom(this.http.get<ConversationDto[]>(`${this.base}${qs}`));
  }

  getById(id: string): Promise<ConversationDetailDto> {
    return firstValueFrom(this.http.get<ConversationDetailDto>(`${this.base}/${id}`));
  }

  sendMessage(
    conversationId: string,
    body: string,
    attachmentUrl?: string,
    attachmentType?: string,
    isNote = false,
    templateId?: string,
  ): Promise<MessageDto> {
    return firstValueFrom(
      this.http.post<MessageDto>(`${this.base}/${conversationId}/messages`, {
        body, attachmentUrl, attachmentType, isNote, templateId,
      }),
    );
  }

  uploadAttachment(file: File): Promise<{ url: string; attachmentType: string; fileName: string; size: number }> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(
      this.http.post<{ url: string; attachmentType: string; fileName: string; size: number }>(
        `${this.base.replace('/conversations', '/attachments')}`, form,
      ),
    );
  }

  close(conversationId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/${conversationId}/close`, {}));
  }

  reopen(conversationId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/${conversationId}/reopen`, {}));
  }

  merge(sourceId: string, targetId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/${sourceId}/merge`, { targetId }));
  }

  snooze(conversationId: string, until: Date | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/${conversationId}/snooze`, { until: until?.toISOString() ?? null }));
  }

  startConversation(channel: string, externalId: string, contactName: string, body: string): Promise<ConversationDetailDto> {
    return firstValueFrom(
      this.http.post<ConversationDetailDto>(`${this.base}/start`, { channel, externalId, contactName, body }),
    );
  }

  getWorkload(): Promise<AgentWorkloadDto[]> {
    return firstValueFrom(
      this.http.get<AgentWorkloadDto[]>(`${API_BASE_URL}/api/crm/inbox/workload`),
    );
  }

  assign(conversationId: string, agentId: string | null, agentName: string | null): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${this.base}/${conversationId}/assign`, { agentId, agentName }),
    );
  }

  link(conversationId: string, contactId?: string, leadId?: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${this.base}/${conversationId}/link`, {
        contactId: contactId || null,
        leadId: leadId || null,
      }),
    );
  }

  getProfile(conversationId: string): Promise<ConversationProfileDto | null> {
    return firstValueFrom(
      this.http.get<ConversationProfileDto>(`${this.base}/${conversationId}/profile`),
    ).catch(() => null);
  }

  getAnalytics(days = 30): Promise<InboxAnalyticsDto> {
    return firstValueFrom(
      this.http.get<InboxAnalyticsDto>(`${API_BASE_URL}/api/crm/inbox/analytics?days=${days}`),
    );
  }

  bulkUpdate(ids: string[], action: string, agentId?: string, agentName?: string): Promise<number> {
    return firstValueFrom(
      this.http.post<number>(`${this.base}/bulk`, { ids, action, agentId, agentName }),
    );
  }

  getWhatsAppTemplates(): Promise<WhatsAppTemplateDto[]> {
    return firstValueFrom(
      this.http.get<WhatsAppTemplateDto[]>(`${API_BASE_URL}/api/crm/whatsapp-templates`),
    );
  }

  createWhatsAppTemplate(req: { name: string; language: string; category: string; bodyText: string }): Promise<WhatsAppTemplateDto> {
    return firstValueFrom(
      this.http.post<WhatsAppTemplateDto>(`${API_BASE_URL}/api/crm/whatsapp-templates`, req),
    );
  }

  updateWhatsAppTemplate(id: string, req: { name: string; language: string; category: string; bodyText: string; isActive: boolean }): Promise<WhatsAppTemplateDto> {
    return firstValueFrom(
      this.http.post<WhatsAppTemplateDto>(`${API_BASE_URL}/api/crm/whatsapp-templates`, { id, ...req }),
    );
  }

  deleteWhatsAppTemplate(id: string): Promise<void> {
    return firstValueFrom(
      this.http.delete<void>(`${API_BASE_URL}/api/crm/whatsapp-templates/${id}`),
    );
  }

  syncWhatsAppTemplates(): Promise<{ added: number; updated: number; total: number }> {
    return firstValueFrom(
      this.http.post<{ added: number; updated: number; total: number }>(
        `${API_BASE_URL}/api/crm/whatsapp-templates/sync`, {}),
    );
  }

  getLabels(): Promise<ConversationLabelDto[]> {
    return firstValueFrom(
      this.http.get<ConversationLabelDto[]>(`${API_BASE_URL}/api/crm/inbox/labels`),
    );
  }

  upsertLabel(id: string | null, name: string, color: string): Promise<ConversationLabelDto> {
    return firstValueFrom(
      this.http.post<ConversationLabelDto>(`${API_BASE_URL}/api/crm/inbox/labels`, { id, name, color }),
    );
  }

  deleteLabel(id: string): Promise<void> {
    return firstValueFrom(
      this.http.delete<void>(`${API_BASE_URL}/api/crm/inbox/labels/${id}`),
    );
  }

  addLabel(conversationId: string, labelId: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${this.base}/${conversationId}/labels/${labelId}`, {}),
    );
  }

  removeLabel(conversationId: string, labelId: string): Promise<void> {
    return firstValueFrom(
      this.http.delete<void>(`${this.base}/${conversationId}/labels/${labelId}`),
    );
  }

  searchMessages(q: string): Promise<MessageSearchResultDto[]> {
    return firstValueFrom(
      this.http.get<MessageSearchResultDto[]>(`${this.base}/search?q=${encodeURIComponent(q)}`),
    );
  }

  getAgents(): Promise<AgentDto[]> {
    return firstValueFrom(
      this.http.get<AgentDto[]>(`${API_BASE_URL}/api/crm/agents`),
    );
  }

  recordCsat(conversationId: string, score: number): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${this.base}/${conversationId}/csat`, { score }),
    );
  }

  deleteConversation(id: string): Promise<void> {
    return firstValueFrom(
      this.http.delete<void>(`${this.base}/${id}`),
    );
  }
}
