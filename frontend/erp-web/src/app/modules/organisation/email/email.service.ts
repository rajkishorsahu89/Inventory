import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export type CommunicationStatus = 'Sent' | 'Failed';
export type DateRangeFilter = 'all' | 'today' | '7d' | '30d' | 'custom';

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface Communication {
  id: string;
  toEmail: string;
  subject: string;
  context: string | null;
  attachmentNames: string | null;
  status: CommunicationStatus;
  errorMessage: string | null;
  retryCount: number;
  createdAt: string;
  lastAttemptAt: string;
}

export interface EmailAccount {
  id: string;
  name: string;
  fromDisplayName: string;
  isDefaultOutgoing: boolean;
  service: string | null;
  domain: string | null;
  enableIncoming: boolean;
  enableOutgoing: boolean;
  createdAt: string;
}

export interface CreateEmailAccountRequest {
  name: string;
  fromDisplayName: string;
  service: string | null;
  domain: string | null;
  enableIncoming: boolean;
  enableOutgoing: boolean;
}

export interface EmailTemplate {
  code: string;
  label: string;
  subject: string;
  body: string;
  placeholders: string[];
  isCustomised: boolean;
}

export interface SavedEmailTemplate {
  id: string;
  name: string;
  category: string;
  subject: string;
  body: string;
  updatedAt: string;
}

@Injectable({ providedIn: 'root' })
export class EmailService {
  private readonly http = inject(HttpClient);

  getCommunications(params?: {
    status?: CommunicationStatus;
    search?: string;
    from?: string;
    to?: string;
    page?: number;
    pageSize?: number;
  }): Promise<PagedResult<Communication>> {
    const p = new URLSearchParams();
    if (params?.status) p.set('status', params.status);
    if (params?.search?.trim()) p.set('search', params.search.trim());
    if (params?.from) p.set('from', params.from);
    if (params?.to) p.set('to', params.to);
    if (params?.page) p.set('page', String(params.page));
    if (params?.pageSize) p.set('pageSize', String(params.pageSize));
    const qs = p.toString();
    return firstValueFrom(this.http.get<PagedResult<Communication>>(
      `${API_BASE_URL}/api/communications${qs ? '?' + qs : ''}`
    ));
  }

  resendCommunication(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${API_BASE_URL}/api/communications/${id}/resend`, {}));
  }

  compose(toEmail: string, subject: string, body: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${API_BASE_URL}/api/communications/compose`, { toEmail, subject, body }));
  }

  getAccounts(): Promise<EmailAccount[]> {
    return firstValueFrom(this.http.get<EmailAccount[]>(`${API_BASE_URL}/api/email-accounts`));
  }

  createAccount(request: CreateEmailAccountRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${API_BASE_URL}/api/email-accounts`, request));
  }

  setDefaultAccount(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${API_BASE_URL}/api/email-accounts/${id}/set-default`, {}));
  }

  deleteAccount(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${API_BASE_URL}/api/email-accounts/${id}`));
  }

  getTemplates(): Promise<EmailTemplate[]> {
    return firstValueFrom(this.http.get<EmailTemplate[]>(`${API_BASE_URL}/api/email-templates`));
  }

  saveTemplate(code: string, subject: string, body: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${API_BASE_URL}/api/email-templates/${code}`, { subject, body }));
  }

  resetTemplate(code: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${API_BASE_URL}/api/email-templates/${code}/reset`, {}));
  }

  getSavedTemplates(): Promise<SavedEmailTemplate[]> {
    return firstValueFrom(this.http.get<SavedEmailTemplate[]>(`${API_BASE_URL}/api/saved-email-templates`));
  }

  createSavedTemplate(name: string, category: string, subject: string, body: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${API_BASE_URL}/api/saved-email-templates`, { name, category, subject, body }));
  }

  updateSavedTemplate(id: string, name: string, category: string, subject: string, body: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${API_BASE_URL}/api/saved-email-templates/${id}`, { name, category, subject, body }));
  }

  updateAccount(id: string, request: CreateEmailAccountRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${API_BASE_URL}/api/email-accounts/${id}`, request));
  }

  deleteSavedTemplate(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${API_BASE_URL}/api/saved-email-templates/${id}`));
  }
}
