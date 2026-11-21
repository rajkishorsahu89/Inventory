import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export type LeadSource = 'Website' | 'Referral' | 'ColdCall' | 'Other';

export interface Lead {
  id: string;
  firstName: string;
  lastName: string;
  company: string;
  email: string;
  phone: string | null;
  source: LeadSource;
  status: string;
  createdAt: string;
  ownerId: string | null;
  followUpAt: string | null;
  campaignName: string | null;
}

export interface LeadBroadcast {
  broadcastId: string;
  name: string;
  templateName: string;
  status: string;
  recipientStatus: 'Pending' | 'Sent' | 'Failed';
  errorMessage: string | null;
  sentAt: string | null;
  createdAt: string;
}

export interface LinkedOpportunity {
  id: string;
  contactId: string;
  title: string;
  estimatedValue: number;
  stage: string;
  expectedCloseDate: string | null;
  createdAt: string;
  ownerId: string | null;
}

export interface CreateLeadRequest {
  firstName: string;
  lastName: string;
  company: string;
  email: string;
  phone: string | null;
  source: LeadSource;
  campaignName?: string | null;
}

export interface ConvertLeadRequest {
  opportunityTitle: string;
  estimatedValue: number;
  expectedCloseDate: string | null;
}

export interface ConvertLeadResult {
  contactId: string;
  opportunityId: string;
}

export interface LeadActivity {
  id: string;
  opportunityId: string | null;
  leadId: string | null;
  type: string;
  notes: string;
  subject: string | null;
  occurredAt: string;
  createdAt: string;
  authorId: string | null;
}

export interface LogLeadActivityRequest {
  type: string;
  notes: string;
  occurredAt: string;
}

export interface SendLeadEmailRequest {
  subject: string;
  body: string;
}

export interface ImportLeadsResult {
  imported: number;
  skipped: number;
  total: number;
  errors: string[];
}

@Injectable({ providedIn: 'root' })
export class LeadService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/crm/leads`;

  getAll(): Promise<Lead[]> {
    return firstValueFrom(this.http.get<Lead[]>(this.baseUrl));
  }

  getById(id: string): Promise<Lead> {
    return firstValueFrom(this.http.get<Lead>(`${this.baseUrl}/${id}`));
  }

  getActivities(id: string): Promise<LeadActivity[]> {
    return firstValueFrom(this.http.get<LeadActivity[]>(`${this.baseUrl}/${id}/activities`));
  }

  logActivity(id: string, request: LogLeadActivityRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/activities`, request));
  }

  // Actually sends the email through the org's outbound mail infrastructure
  // (see IEmailSender), unlike logActivity above which only ever records a note.
  sendEmail(id: string, request: SendLeadEmailRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/send-email`, request));
  }

  create(request: CreateLeadRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: CreateLeadRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  checkDuplicate(email: string, phone?: string | null): Promise<Lead[]> {
    const params: Record<string, string> = {};
    if (email) params['email'] = email;
    if (phone) params['phone'] = phone;
    return firstValueFrom(this.http.get<Lead[]>(`${this.baseUrl}/check-duplicate`, { params }));
  }

  markContacted(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/contact`, {}));
  }

  qualify(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/qualify`, {}));
  }

  disqualify(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/disqualify`, {}));
  }

  convert(id: string, request: ConvertLeadRequest): Promise<ConvertLeadResult> {
    return firstValueFrom(this.http.post<ConvertLeadResult>(`${this.baseUrl}/${id}/convert`, request));
  }

  reassign(id: string, newOwnerId: string | null): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}/owner`, { newOwnerId }));
  }

  importFile(file: File): Promise<ImportLeadsResult> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(this.http.post<ImportLeadsResult>(`${this.baseUrl}/import`, form));
  }

  getLinkedOpportunities(id: string): Promise<LinkedOpportunity[]> {
    return firstValueFrom(this.http.get<LinkedOpportunity[]>(`${this.baseUrl}/${id}/opportunities`));
  }

  getBroadcasts(id: string): Promise<LeadBroadcast[]> {
    return firstValueFrom(this.http.get<LeadBroadcast[]>(`${this.baseUrl}/${id}/broadcasts`));
  }

  setFollowUp(id: string, followUpAt: string | null): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}/follow-up`, { followUpAt }));
  }

  updateNote(leadId: string, activityId: string, notes: string): Promise<void> {
    return firstValueFrom(this.http.patch<void>(`${this.baseUrl}/${leadId}/activities/${activityId}`, { notes }));
  }
}
