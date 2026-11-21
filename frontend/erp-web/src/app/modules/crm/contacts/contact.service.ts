import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Contact {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phone: string | null;
  companyName: string;
  leadId: string | null;
  createdAt: string;
  isActive: boolean;
  followUpAt: string | null;
}

export interface CreateContactRequest {
  firstName: string;
  lastName: string;
  email: string;
  phone: string | null;
  companyName: string;
}

export interface ContactActivity {
  id: string;
  opportunityId: string | null;
  leadId: string | null;
  contactId: string | null;
  type: string;
  notes: string;
  subject: string | null;
  occurredAt: string;
  createdAt: string;
  authorId: string | null;
}

export interface LogContactActivityRequest {
  type: string;
  notes: string;
  occurredAt: string;
}

export interface SendContactEmailRequest {
  subject: string;
  body: string;
}

export interface ContactBroadcast {
  broadcastId: string;
  name: string;
  templateName: string;
  status: string;
  recipientStatus: 'Pending' | 'Sent' | 'Failed';
  errorMessage: string | null;
  sentAt: string | null;
  createdAt: string;
}

@Injectable({ providedIn: 'root' })
export class ContactService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/crm/contacts`;

  getAll(): Promise<Contact[]> {
    return firstValueFrom(this.http.get<Contact[]>(this.baseUrl));
  }

  getById(id: string): Promise<Contact> {
    return firstValueFrom(this.http.get<Contact>(`${this.baseUrl}/${id}`));
  }

  getActivities(id: string): Promise<ContactActivity[]> {
    return firstValueFrom(this.http.get<ContactActivity[]>(`${this.baseUrl}/${id}/activities`));
  }

  logActivity(id: string, request: LogContactActivityRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/activities`, request));
  }

  // Actually sends the email through the org's outbound mail infrastructure
  // (see IEmailSender), unlike logActivity above which only ever records a note.
  sendEmail(id: string, request: SendContactEmailRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/send-email`, request));
  }

  create(request: CreateContactRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: CreateContactRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  deactivate(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/deactivate`, {}));
  }

  activate(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/activate`, {}));
  }

  bulkDeactivate(ids: string[]): Promise<number> {
    return firstValueFrom(this.http.post<number>(`${this.baseUrl}/bulk-deactivate`, { ids }));
  }

  getBroadcasts(id: string): Promise<ContactBroadcast[]> {
    return firstValueFrom(this.http.get<ContactBroadcast[]>(`${this.baseUrl}/${id}/broadcasts`));
  }

  setFollowUp(id: string, followUpAt: string | null): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}/follow-up`, { followUpAt }));
  }

  updateNote(contactId: string, activityId: string, notes: string): Promise<void> {
    return firstValueFrom(this.http.patch<void>(`${this.baseUrl}/${contactId}/activities/${activityId}`, { notes }));
  }

  checkDuplicate(email: string, phone?: string | null): Promise<Contact[]> {
    const params: Record<string, string> = {};
    if (email) params['email'] = email;
    if (phone) params['phone'] = phone;
    return firstValueFrom(this.http.get<Contact[]>(`${this.baseUrl}/check-duplicate`, { params }));
  }

  getSalesHistory(id: string): Promise<ContactSalesHistory> {
    return firstValueFrom(this.http.get<ContactSalesHistory>(`${this.baseUrl}/${id}/sales-history`));
  }
}

export interface SalesOrderSummary {
  id: string;
  soNumber: string;
  customerName: string;
  status: string;
  orderDate: string;
  total: number;
  currency: string;
}

export interface InvoiceSummary {
  id: string;
  invoiceNumber: string;
  invoiceDate: string;
  dueDate: string | null;
  totalAmount: number;
  amountPaid: number;
  status: string;
}

export interface ContactSalesHistory {
  orders: SalesOrderSummary[];
  invoices: InvoiceSummary[];
}
