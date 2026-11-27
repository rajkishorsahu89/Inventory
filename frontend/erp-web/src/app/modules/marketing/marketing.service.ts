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

  // ── Campaign Scheduler ────────────────────────────────────────────────────

  getScheduledCampaigns(): Promise<ScheduledCampaign[]> {
    return firstValueFrom(this.http.get<ScheduledCampaign[]>(`${API_BASE_URL}/api/marketing/schedules`));
  }

  updateCampaignSchedule(id: string, scheduledAt: string | null, recurringType: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${API_BASE_URL}/api/marketing/schedules/${id}`, { scheduledAt, recurringType }));
  }

  // ── A/B Testing ───────────────────────────────────────────────────────────

  getAbTests(): Promise<AbTest[]> {
    return firstValueFrom(this.http.get<AbTest[]>(`${API_BASE_URL}/api/marketing/ab-tests`));
  }

  createAbTest(req: CreateAbTestRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${API_BASE_URL}/api/marketing/ab-tests`, req));
  }

  startAbTest(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${API_BASE_URL}/api/marketing/ab-tests/${id}/start`, {}));
  }

  pickAbTestWinner(id: string, winnerId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${API_BASE_URL}/api/marketing/ab-tests/${id}/winner`, { winnerId }));
  }

  deleteAbTest(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${API_BASE_URL}/api/marketing/ab-tests/${id}`));
  }

  // ── Link Tracker ──────────────────────────────────────────────────────────

  getTrackedLinks(): Promise<TrackedLink[]> {
    return firstValueFrom(this.http.get<TrackedLink[]>(`${API_BASE_URL}/api/marketing/tracked-links`));
  }

  createTrackedLink(req: CreateTrackedLinkRequest): Promise<TrackedLink> {
    return firstValueFrom(this.http.post<TrackedLink>(`${API_BASE_URL}/api/marketing/tracked-links`, req));
  }

  deleteTrackedLink(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${API_BASE_URL}/api/marketing/tracked-links/${id}`));
  }

  // ── Campaign ROI ──────────────────────────────────────────────────────────

  getCampaignRois(): Promise<CampaignRoi[]> {
    return firstValueFrom(this.http.get<CampaignRoi[]>(`${API_BASE_URL}/api/marketing/roi`));
  }

  setCampaignRoi(campaignId: string, revenueGoal: number): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${API_BASE_URL}/api/marketing/roi/${campaignId}`, { revenueGoal }));
  }

  updateCampaignActualRevenue(campaignId: string, actualRevenue: number): Promise<void> {
    return firstValueFrom(this.http.patch<void>(`${API_BASE_URL}/api/marketing/roi/${campaignId}/actual`, { actualRevenue }));
  }

  // ── Contact Import ────────────────────────────────────────────────────────

  importContacts(req: ContactImportRequest): Promise<ContactImport> {
    return firstValueFrom(this.http.post<ContactImport>(`${API_BASE_URL}/api/marketing/contact-imports`, req));
  }

  getImportHistory(): Promise<ContactImport[]> {
    return firstValueFrom(this.http.get<ContactImport[]>(`${API_BASE_URL}/api/marketing/contact-imports`));
  }

  // ── Opt-in / Opt-out ─────────────────────────────────────────────────────

  getConsents(page = 1, pageSize = 50): Promise<ContactConsent[]> {
    return firstValueFrom(this.http.get<ContactConsent[]>(`${API_BASE_URL}/api/marketing/consents?page=${page}&pageSize=${pageSize}`));
  }

  updateConsent(contactId: string, channel: string, status: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${API_BASE_URL}/api/marketing/consents/${contactId}`, { channel, status }));
  }

  bulkOptOut(contactIds: string[], channel: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${API_BASE_URL}/api/marketing/consents/bulk-opt-out`, { contactIds, channel }));
  }

  // ── Web Forms ─────────────────────────────────────────────────────────────

  getForms(): Promise<OptInForm[]> {
    return firstValueFrom(this.http.get<OptInForm[]>(`${API_BASE_URL}/api/marketing/forms`));
  }

  createForm(req: CreateFormRequest): Promise<OptInForm> {
    return firstValueFrom(this.http.post<OptInForm>(`${API_BASE_URL}/api/marketing/forms`, req));
  }

  updateForm(id: string, req: CreateFormRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${API_BASE_URL}/api/marketing/forms/${id}`, req));
  }

  deleteForm(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${API_BASE_URL}/api/marketing/forms/${id}`));
  }

  // ── QR Codes ──────────────────────────────────────────────────────────────

  getQrCodes(): Promise<MarketingQrCode[]> {
    return firstValueFrom(this.http.get<MarketingQrCode[]>(`${API_BASE_URL}/api/marketing/qr-codes`));
  }

  createQrCode(req: CreateQrCodeRequest): Promise<MarketingQrCode> {
    return firstValueFrom(this.http.post<MarketingQrCode>(`${API_BASE_URL}/api/marketing/qr-codes`, req));
  }

  deleteQrCode(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${API_BASE_URL}/api/marketing/qr-codes/${id}`));
  }

  // ── WhatsApp Catalog ──────────────────────────────────────────────────────

  getCatalogProducts(): Promise<CatalogProduct[]> {
    return firstValueFrom(this.http.get<CatalogProduct[]>(`${API_BASE_URL}/api/marketing/catalog/products`));
  }

  sendCatalog(req: SendCatalogRequest): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${API_BASE_URL}/api/marketing/catalog/send`, req));
  }

  // ── Audience Insights ─────────────────────────────────────────────────────

  getAudienceInsights(): Promise<AudienceInsights> {
    return firstValueFrom(this.http.get<AudienceInsights>(`${API_BASE_URL}/api/marketing/audience-insights`));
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

// ── Scheduler ─────────────────────────────────────────────────────────────
export interface ScheduledCampaign {
  id: string;
  name: string;
  channel: string;
  templateName: string;
  status: string;
  scheduledAt: string;
  recurringType: 'None' | 'Daily' | 'Weekly' | 'Monthly';
  nextRunAt: string | null;
  totalCount: number;
}

// ── A/B Testing ───────────────────────────────────────────────────────────
export interface AbTest {
  id: string;
  name: string;
  status: 'Draft' | 'Running' | 'Completed';
  splitPercent: number;
  winnerCriteria: 'DeliveryRate' | 'ClickRate';
  createdAt: string;
  startedAt: string | null;
  endedAt: string | null;
  winnerId: string | null;
  variantA: AbTestVariant;
  variantB: AbTestVariant;
}

export interface AbTestVariant {
  id: string;
  label: string;
  templateId: string;
  templateName: string;
  sentCount: number;
  deliveredCount: number;
  clickCount: number;
}

export interface CreateAbTestRequest {
  name: string;
  splitPercent: number;
  winnerCriteria: string;
  variantATemplateId: string;
  variantATemplateName: string;
  variantBTemplateId: string;
  variantBTemplateName: string;
  recipientSegmentId?: string | null;
}

// ── Link Tracker ──────────────────────────────────────────────────────────
export interface TrackedLink {
  id: string;
  originalUrl: string;
  shortCode: string;
  shortUrl: string;
  utmSource: string | null;
  utmMedium: string | null;
  utmCampaign: string | null;
  utmTerm: string | null;
  utmContent: string | null;
  clickCount: number;
  uniqueClicks: number;
  lastClickAt: string | null;
  createdAt: string;
}

export interface CreateTrackedLinkRequest {
  originalUrl: string;
  utmSource?: string | null;
  utmMedium?: string | null;
  utmCampaign?: string | null;
  utmTerm?: string | null;
  utmContent?: string | null;
}

// ── Campaign ROI ──────────────────────────────────────────────────────────
export interface CampaignRoi {
  campaignId: string;
  campaignName: string;
  channel: string;
  sentCount: number;
  revenueGoal: number;
  actualRevenue: number;
  roiPercent: number;
  currency: string;
}

// ── Contact Import ────────────────────────────────────────────────────────
export interface ContactImport {
  id: string;
  fileName: string;
  totalRows: number;
  importedCount: number;
  failedCount: number;
  status: 'Processing' | 'Completed' | 'Failed';
  createdAt: string;
  targetSegmentId: string | null;
  targetSegmentName: string | null;
}

export interface ContactImportRequest {
  contacts: { phone: string; name: string; optedIn: boolean }[];
  targetSegmentId?: string | null;
  dedup: boolean;
}

// ── Consent ───────────────────────────────────────────────────────────────
export interface ContactConsent {
  contactId: string;
  contactName: string;
  phone: string;
  whatsapp: 'OptedIn' | 'OptedOut' | 'Unknown';
  email: 'OptedIn' | 'OptedOut' | 'Unknown';
  sms: 'OptedIn' | 'OptedOut' | 'Unknown';
  updatedAt: string;
}

// ── Web Forms ─────────────────────────────────────────────────────────────
export interface OptInForm {
  id: string;
  name: string;
  fields: FormField[];
  targetSegmentId: string | null;
  targetSegmentName: string | null;
  submissionsCount: number;
  isActive: boolean;
  createdAt: string;
  embedToken: string;
}

export interface FormField {
  id: string;
  label: string;
  type: 'text' | 'email' | 'phone' | 'select' | 'checkbox';
  required: boolean;
  options?: string[];
}

export interface CreateFormRequest {
  name: string;
  fields: FormField[];
  targetSegmentId?: string | null;
}

// ── QR Codes ──────────────────────────────────────────────────────────────
export interface MarketingQrCode {
  id: string;
  name: string;
  whatsappNumber: string;
  prefillText: string;
  targetUrl: string;
  targetSegmentId: string | null;
  targetSegmentName: string | null;
  scansCount: number;
  createdAt: string;
}

export interface CreateQrCodeRequest {
  name: string;
  whatsappNumber: string;
  prefillText?: string;
  targetSegmentId?: string | null;
}

// ── Catalog ───────────────────────────────────────────────────────────────
export interface CatalogProduct {
  id: string;
  name: string;
  sku: string | null;
  description: string | null;
  price: number;
  currency: string;
  imageUrl: string | null;
  inStock: boolean;
}

export interface SendCatalogRequest {
  productIds: string[];
  segmentId: string;
  headerText?: string;
  bodyText?: string;
  footerText?: string;
}

// ── Audience Insights ─────────────────────────────────────────────────────
export interface AudienceInsights {
  totalContacts: number;
  activeContacts: number;
  churnRate: number;
  avgEngagementRate: number;
  topResponders: TopResponder[];
  engagementTrend: { month: string; rate: number }[];
  segmentOverlap: SegmentOverlap[];
}

export interface TopResponder {
  contactId: string;
  contactName: string;
  phone: string;
  responseCount: number;
  lastResponseAt: string;
}

export interface SegmentOverlap {
  segmentAId: string;
  segmentAName: string;
  segmentBId: string;
  segmentBName: string;
  overlapCount: number;
  overlapPercent: number;
}
