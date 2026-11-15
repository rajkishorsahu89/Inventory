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
  wabaId?: string;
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
  wabaId?: string;
  pageId?: string;
  smtpHost?: string;
  smtpPort?: number;
  smtpUseSsl: boolean;
  smtpUser?: string;
  smtpPassword?: string;
  fromAddress?: string;
  fromName?: string;
}

export interface AssignmentRuleAgentDto {
  agentId: string;
  agentName: string;
}

export interface AssignmentRuleDto {
  id: string;
  channel: string | null;
  strategy: 'Direct' | 'RoundRobin';
  priority: number;
  isActive: boolean;
  directAgentId: string | null;
  directAgentName: string | null;
  agentPool: AssignmentRuleAgentDto[];
}

@Injectable({ providedIn: 'root' })
export class InboxSettingsService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/crm/inbox-settings`;
  private readonly rulesBase = `${API_BASE_URL}/api/crm/inbox/assignment-rules`;

  getAll(): Promise<InboxSettingDto[]> {
    return firstValueFrom(this.http.get<InboxSettingDto[]>(this.base));
  }

  save(channel: string, req: SaveInboxSettingRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/${channel}`, req));
  }

  getRules(): Promise<AssignmentRuleDto[]> {
    return firstValueFrom(this.http.get<AssignmentRuleDto[]>(this.rulesBase));
  }

  upsertRule(req: Omit<AssignmentRuleDto, 'id'> & { id?: string }): Promise<AssignmentRuleDto> {
    return firstValueFrom(this.http.post<AssignmentRuleDto>(this.rulesBase, {
      id: req.id ?? null,
      channel: req.channel,
      strategy: req.strategy,
      priority: req.priority,
      isActive: req.isActive,
      directAgentId: req.directAgentId,
      directAgentName: req.directAgentName,
      agentPool: req.agentPool,
    }));
  }

  deleteRule(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.rulesBase}/${id}`));
  }
}
