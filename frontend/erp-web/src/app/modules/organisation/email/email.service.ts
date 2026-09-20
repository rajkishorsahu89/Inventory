import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export type CommunicationStatus = 'Sent' | 'Failed';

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
  createdAt: string;
}

export interface EmailTemplate {
  code: string;
  label: string;
  subject: string;
  body: string;
  placeholders: string[];
  isCustomised: boolean;
}

@Injectable({ providedIn: 'root' })
export class EmailService {
  private readonly http = inject(HttpClient);

  getCommunications(status?: CommunicationStatus): Promise<Communication[]> {
    const url = status
      ? `${API_BASE_URL}/api/communications?status=${status}`
      : `${API_BASE_URL}/api/communications`;
    return firstValueFrom(this.http.get<Communication[]>(url));
  }

  resendCommunication(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${API_BASE_URL}/api/communications/${id}/resend`, {}));
  }

  getAccounts(): Promise<EmailAccount[]> {
    return firstValueFrom(this.http.get<EmailAccount[]>(`${API_BASE_URL}/api/email-accounts`));
  }

  createAccount(name: string, fromDisplayName: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${API_BASE_URL}/api/email-accounts`, { name, fromDisplayName }));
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
}
