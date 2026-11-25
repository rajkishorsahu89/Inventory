import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface MarketingCampaign {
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

export interface CampaignRecipient {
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

export interface CreateCampaignRequest {
  name: string;
  channel: string;
  templateId: string;
  templateName: string;
  recipients: RecipientInput[];
  scheduledAt?: string | null;
}

export interface AudienceSegment {
  id: string;
  name: string;
  description: string;
  memberCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface AudienceSegmentMember {
  id: string;
  phone: string;
  contactName: string;
  contactId: string | null;
}

export interface MemberInput {
  phone: string;
  contactName: string;
  contactId?: string | null;
}

export interface WaTemplate {
  id: string;
  channel: string;
  name: string;
  language: string;
  category: string;
  bodyText: string;
  isActive: boolean;
  metaTemplateId?: string | null;
  quickReplyButtons?: string[] | null;
  lastSyncedAt?: string | null;
}

@Injectable({ providedIn: 'root' })
export class MarketingService {
  private readonly http = inject(HttpClient);
  private readonly broadcastUrl = `${API_BASE_URL}/api/crm/broadcasts`;
  private readonly templatesUrl = `${API_BASE_URL}/api/crm/whatsapp-templates`;
  private readonly segmentsUrl = `${API_BASE_URL}/api/crm/audience-segments`;

  // ── Campaigns ─────────────────────────────────────────────────────────────

  getCampaigns(): Promise<MarketingCampaign[]> {
    return firstValueFrom(this.http.get<MarketingCampaign[]>(this.broadcastUrl));
  }

  getCampaignById(id: string): Promise<MarketingCampaign> {
    return firstValueFrom(this.http.get<MarketingCampaign>(`${this.broadcastUrl}/${id}`));
  }

  createCampaign(req: CreateCampaignRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.broadcastUrl, req));
  }

  launchCampaign(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.broadcastUrl}/${id}/send`, {}));
  }

  retryCampaign(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.broadcastUrl}/${id}/retry`, {}));
  }

  getCampaignRecipients(id: string): Promise<CampaignRecipient[]> {
    return firstValueFrom(this.http.get<CampaignRecipient[]>(`${this.broadcastUrl}/${id}/recipients`));
  }

  // ── Audience Segments ─────────────────────────────────────────────────────

  getSegments(): Promise<AudienceSegment[]> {
    return firstValueFrom(this.http.get<AudienceSegment[]>(this.segmentsUrl));
  }

  createSegment(name: string, description: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.segmentsUrl, { name, description }));
  }

  updateSegment(id: string, name: string, description: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.segmentsUrl}/${id}`, { name, description }));
  }

  deleteSegment(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.segmentsUrl}/${id}`));
  }

  getSegmentMembers(id: string): Promise<AudienceSegmentMember[]> {
    return firstValueFrom(this.http.get<AudienceSegmentMember[]>(`${this.segmentsUrl}/${id}/members`));
  }

  setSegmentMembers(id: string, members: MemberInput[]): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.segmentsUrl}/${id}/members`, { members }));
  }

  // ── Templates ─────────────────────────────────────────────────────────────

  getTemplates(channel?: string): Promise<WaTemplate[]> {
    const url = channel ? `${this.templatesUrl}?channel=${encodeURIComponent(channel)}` : this.templatesUrl;
    return firstValueFrom(this.http.get<WaTemplate[]>(url));
  }

  createTemplate(req: { channel: string; name: string; language: string; category: string; bodyText: string }): Promise<WaTemplate> {
    return firstValueFrom(this.http.post<WaTemplate>(this.templatesUrl, req));
  }

  updateTemplate(id: string, req: { channel: string; name: string; language: string; category: string; bodyText: string; isActive: boolean }): Promise<WaTemplate> {
    return firstValueFrom(this.http.post<WaTemplate>(this.templatesUrl, { id, ...req }));
  }

  deleteTemplate(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.templatesUrl}/${id}`));
  }

  syncTemplates(channel = 'WhatsApp'): Promise<{ added: number; updated: number; total: number }> {
    return firstValueFrom(this.http.post<{ added: number; updated: number; total: number }>(`${this.templatesUrl}/sync?channel=${encodeURIComponent(channel)}`, {}));
  }

  // ── Social Pages ──────────────────────────────────────────────────────────

  getSocialPages(): Promise<SocialPage[]> {
    return firstValueFrom(this.http.get<SocialPage[]>(`${API_BASE_URL}/api/marketing/social-pages`));
  }

  connectPage(req: { socialNetwork: string; pageId: string; pageName: string; pageAccessToken: string }): Promise<SocialPage> {
    return firstValueFrom(this.http.post<SocialPage>(`${API_BASE_URL}/api/marketing/social-pages`, req));
  }

  disconnectPage(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${API_BASE_URL}/api/marketing/social-pages/${id}`));
  }

  getPagePosts(id: string): Promise<SocialPost[]> {
    return firstValueFrom(this.http.get<SocialPost[]>(`${API_BASE_URL}/api/marketing/social-pages/${id}/posts`));
  }

  createPost(id: string, req: { message: string; imageUrl?: string | null; scheduledAt?: string | null }): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${API_BASE_URL}/api/marketing/social-pages/${id}/posts`, req));
  }

  deletePost(pageId: string, postId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${API_BASE_URL}/api/marketing/social-pages/${pageId}/posts/${postId}`));
  }

  // ── Automations ───────────────────────────────────────────────────────────

  getAutomations(): Promise<BroadcastAutomation[]> {
    return firstValueFrom(this.http.get<BroadcastAutomation[]>(`${API_BASE_URL}/api/crm/broadcast-automations`));
  }

  createAutomation(req: CreateAutomationRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${API_BASE_URL}/api/crm/broadcast-automations`, req));
  }

  updateAutomation(id: string, req: CreateAutomationRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${API_BASE_URL}/api/crm/broadcast-automations/${id}`, req));
  }

  setAutomationActive(id: string, isActive: boolean): Promise<void> {
    return firstValueFrom(this.http.patch<void>(`${API_BASE_URL}/api/crm/broadcast-automations/${id}/active`, { isActive }));
  }

  deleteAutomation(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${API_BASE_URL}/api/crm/broadcast-automations/${id}`));
  }
}

// ── Social Pages ──────────────────────────────────────────────────────────

export interface SocialPage {
  id: string;
  socialNetwork: 'Facebook' | 'Instagram';
  pageId: string;
  pageName: string;
  instagramAccountId: string | null;
  connectedAt: string;
}

export interface SocialPost {
  id: string;
  message: string;
  imageUrl: string | null;
  link: string | null;
  createdAt: string;
  likes: number;
  comments: number;
  shares: number;
  reach: number;
  isScheduled: boolean;
  scheduledAt: string | null;
}

export interface BroadcastAutomation {
  id: string;
  name: string;
  channel: string;
  triggerEvent: string;
  templateId: string;
  templateName: string;
  agentScript: string | null;
  isActive: boolean;
  createdAt: string;
  totalFired: number;
  lastFiredAt: string | null;
}

export interface CreateAutomationRequest {
  name: string;
  channel: string;
  triggerEvent: string;
  templateId: string;
  templateName: string;
  agentScript?: string | null;
}
